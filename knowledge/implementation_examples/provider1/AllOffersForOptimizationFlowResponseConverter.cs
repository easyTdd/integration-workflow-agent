using MrOrange.Framework;
using MrOrange.Framework.Monetary;
using Copilot.CommonDataHolders;
using Copilot.CommonDataHolders.Geographics.IATA;
using Copilot.CommonDataHolders.Results.TransportEvent;
using Copilot.CommonDataHolders.Results.TransportEvent.Air;
using Copilot.Source.Optimization.Models;
using Copilot.Source.Services;
using Copilot.Sources.Provider1.ApiFlows.Responses;
using Copilot.Sources.Provider1.Models.Optimization;
using Copilot.Sources.Provider1.Parameters;
using Copilot.Sources.Provider1.Services.Common.Models;
using Copilot.Sources.Ndc.Contracts.v18._2.Models;
using Copilot.Sources.Ndc.Contracts.v18._2.Models.AirShoppingResponse;
using Copilot.Sources.Ndc.Contracts.v18._2.Models.CommonShoppingResponseTypes;
using Copilot.Utility.Results;
using System.Collections.Generic;
using System;
using System.Linq;

namespace Copilot.Sources.Provider1.Services.Optimization;

[ScopedLifecycle]
public class AllOffersForOptimizationFlowResponseConverter(
	IExchangeRateProvider exchangeRateProvider,
	IResolver<CabinTypeRaw, CabinType> cabinTypeResolver,
	IResolver<
		AlternativeAncillaryProductKeysListRaw,
		IReadOnlyList<AlternativeAncillaryProductKeys>> alternativeAncillaryProductKeysListResolver)
	: IDomainConverter<
		ResultRaw<AllOffersForOptimizationParameter, AllOffersForOptimizationFlowResponse>,
		IReadOnlyList<OfferForOptimization<OfferIdentifier>>
	>
{
	private readonly Dictionary<string, ExchangeRate> exchangeRateCache = new();

	public IReadOnlyList<OfferForOptimization<OfferIdentifier>> Convert(
		ResultRaw<AllOffersForOptimizationParameter, AllOffersForOptimizationFlowResponse> raw)
	{
		if (raw.Response == null
			|| raw.SourceParameter == null)
		{
			throw new ArgumentException(
				$"{nameof(raw)} must contain valid response and source parameter.",
				nameof(raw)
			);
		}

		var airShoppingResponse = raw
			.Response
			.AirShoppingResponse
			.GetResponse<ResponseType>();

		if (airShoppingResponse == null)
		{
			return Array.Empty<OfferForOptimization<OfferIdentifier>>();
		}

		var dataLists = airShoppingResponse
			.DataLists;

		var priceClassDictionary = ResolvePriceClassDictionary(dataLists);
		var paxJourneyDictionary = ResolveJourneyDictionary(dataLists);
		var paxSegmentDictionary = ResolveSegmentDictionary(dataLists);
		var baggageAllowanceDictionary = ResolveBaggageAllowanceDictionary(dataLists);

		var signaturesPerJourney = ResolveSignaturesPerJourney(dataLists);

		var relevantOffers = airShoppingResponse
			.OffersGroup
			.CarrierOffers
			.SelectMany(x => x.Offer)
			.Where(
				x => ResolveRouteSignature(x, signaturesPerJourney) == raw.SourceParameter.SearchCriteria.RouteSignature
			)
			.ToArray();

		var paxJourneyFightInfos = ResolvePaxJourneyFlightInfos(
			relevantOffers,
			paxJourneyDictionary,
			paxSegmentDictionary
		);

		var baggageAllowanceAlternativeAirAncillaryProductKeyList
			= ResolveBaggageAllowanceAlternativeAncillaryProductKeys(
				relevantOffers,
				baggageAllowanceDictionary,
				raw.SourceParameter.BaggageAllowanceAirAncillaryProductKeyMap
			);

		return relevantOffers
			.Select(
				x => new OfferForOptimization<OfferIdentifier>(
					new OfferIdentifier(x.OfferID, x.OwnerCode),
					ResolvePrice(x, raw.SourceParameter.SearchCriteria.CurrencyCode),
					ResolveMappedAncillaries(
						x, 
						baggageAllowanceDictionary,
						paxJourneyFightInfos,
						baggageAllowanceAlternativeAirAncillaryProductKeyList
					),
					ResolveCabinTypesPerSegment(
						x,
						priceClassDictionary,
						paxJourneyDictionary
					),
					raw
						.SourceParameter
						.TransactionDetails
						.SearchId
				)
			)
			.ToArray();
	}

	private IReadOnlyDictionary<string, PriceClassType> ResolvePriceClassDictionary(DataListsType dataLists)
	{
		return dataLists
			.PriceClassList
			.ToDictionary(
				x => x.PriceClassID,
				x => x
			);
	}

	private IReadOnlyDictionary<string, PaxJourneyType> ResolveJourneyDictionary(DataListsType dataLists)
	{
		return dataLists
			.PaxJourneyList
			.ToDictionary(
				x => x.PaxJourneyID,
				x => x
			);
	}

	private IReadOnlyDictionary<string, PaxSegmentType> ResolveSegmentDictionary(DataListsType dataLists)
	{
		return dataLists
			.PaxSegmentList
			.ToDictionary(
				x => x.PaxSegmentID,
				x => x
			);
	}

	private IReadOnlyDictionary<string, BaggageAllowanceType> ResolveBaggageAllowanceDictionary(DataListsType dataLists)
	{
		return dataLists
			.BaggageAllowanceList
			.ToDictionary(
				x => x.BaggageAllowanceID,
				x => x
			);
	}

	private IReadOnlyDictionary<string, string> ResolveSignaturesPerJourney(DataListsType dataLists)
	{
		var signaturesPerSegment = dataLists
			.PaxSegmentList
			.ToDictionary(
				x => x.PaxSegmentID,
				ResolveSegmentSignature
			);

		return dataLists
			.PaxJourneyList
			.ToDictionary(
				x => x.PaxJourneyID,
				journey => string.Join(
					"/",
					journey
						.PaxSegmentRefID
						.Select(paxSegmentRef => signaturesPerSegment[paxSegmentRef])
				)
			);
	}

	private string ResolveSegmentSignature(PaxSegmentType paxSegment)
	{
		return SegmentSignatureResolver
			.Resolve(
				paxSegment.Dep.IATALocationCode,
				paxSegment.Arrival.IATALocationCode,
				paxSegment.MarketingCarrierInfo.CarrierDesigCode,
				paxSegment.MarketingCarrierInfo.MarketingCarrierFlightNumberText
			);
	}

	private string ResolveRouteSignature(
		Offer1Type offer,
		IReadOnlyDictionary<string, string> signaturesPerJourney)
	{
		return string
			.Join(
				"/",
				offer
					.JourneyOverview
					.JourneyPriceClass
					.Select(x => signaturesPerJourney[x.PaxJourneyRefID])
			);
	}

	private IReadOnlyDictionary<string, FlightInfo[]> ResolvePaxJourneyFlightInfos(
		IEnumerable<Offer1Type> relevantOffers,
		IReadOnlyDictionary<string, PaxJourneyType> paxJourneyDictionary,
		IReadOnlyDictionary<string, PaxSegmentType> paxSegmentDictionary)
	{
		var relevantPaxJourneys = relevantOffers
			.SelectMany(
				x => x
					.JourneyOverview
					.JourneyPriceClass
					.Select(
						(y, index) =>
						(
							y.PaxJourneyRefID,
							SegmentGroup: index + 1
						)
					)
			)
			.Distinct();

		return relevantPaxJourneys
			.ToDictionary(
				x => x.PaxJourneyRefID,
				x => paxJourneyDictionary[x.PaxJourneyRefID]
					.PaxSegmentRefID
					.Select(
						s =>
							new FlightInfo(
								new Airport(new IATACode(paxSegmentDictionary[s].Dep.IATALocationCode)),
								new Airport(new IATACode(paxSegmentDictionary[s].Arrival.IATALocationCode)),
								paxSegmentDictionary[s].Dep.AircraftScheduledDateTime,
								new Airline(paxSegmentDictionary[s].MarketingCarrierInfo.CarrierDesigCode),
								new Airline(
									paxSegmentDictionary[s].OperatingCarrierInfo?.CarrierDesigCode
									?? paxSegmentDictionary[s].MarketingCarrierInfo.CarrierDesigCode
								),
								paxSegmentDictionary[s].MarketingCarrierInfo.MarketingCarrierFlightNumberText,
								new Aircraft(
									paxSegmentDictionary[s].DatedOperatingLeg[0].IATAAircraftType.IATAAircraftTypeCode
								),
								x.SegmentGroup
							)
					)
					.ToArray()
			);
	}

	private IReadOnlyDictionary<string, IReadOnlyList<AlternativeAncillaryProductKeys>>
		ResolveBaggageAllowanceAlternativeAncillaryProductKeys(
			IReadOnlyList<Offer1Type> relevantOffers,
			IReadOnlyDictionary<string, BaggageAllowanceType> baggageAllowanceDictionary,
			IReadOnlyDictionary<string, string> baggageAllowanceAirAncillaryProductKeyMap)
	{
		var relevantBaggageAllowances = relevantOffers
			.SelectMany(x => x.BaggageAllowance.Select(ba => ba.BaggageAllowanceRefID))
			.Distinct();

		return relevantBaggageAllowances
			.ToDictionary(
				x => x,
				x => alternativeAncillaryProductKeysListResolver
					.Resolve(
						new AlternativeAncillaryProductKeysListRaw(
							baggageAllowanceDictionary[x].TypeCode.ToString(),
							baggageAllowanceAirAncillaryProductKeyMap
						)
					)
			);
	}

	private Money ResolvePrice(
		Offer1Type offer,
		string currencyCode)
	{
		var totalAmount = offer.TotalPrice.TotalAmount;

		var exchangeRate = ResolveRate(
			totalAmount.CurCode,
			currencyCode
		);

		return new Money(
			currencyCode,
			totalAmount.Value * exchangeRate.Rate
		);
	}

	private ExchangeRate ResolveRate(
		string fromCurrencyCode,
		string toCurrencyCode)
	{
		if (fromCurrencyCode == toCurrencyCode)
		{
			return new ExchangeRate(fromCurrencyCode, toCurrencyCode, 1);
		}

		if (exchangeRateCache.TryGetValue(fromCurrencyCode, out var resolveRate))
		{
			return resolveRate;
		}

		var rate = exchangeRateProvider.Get(fromCurrencyCode, toCurrencyCode);

		exchangeRateCache[fromCurrencyCode] = rate;

		return rate;
	}

	private IMappedAncillaries ResolveMappedAncillaries(
		Offer1Type offer,
		IReadOnlyDictionary<string, BaggageAllowanceType> baggageAllowanceDictionary,
		IReadOnlyDictionary<string, FlightInfo[]> paxJourneyFightInfos,
		IReadOnlyDictionary<string, IReadOnlyList<AlternativeAncillaryProductKeys>> baggageAllowanceAlternativeAirAncillaryProductKeyList)
	{
		return new MappedAncillaries(
			offer
				.BaggageAllowance
				.Where(x => HasQuantity(baggageAllowanceDictionary, x))
				.Where(x => PaxMatches(offer, x))
				.Select(
					x => (
						AlternativeAncillaryProductKeys: baggageAllowanceAlternativeAirAncillaryProductKeyList[
							x.BaggageAllowanceRefID],
						FlightInfos: x.PaxJourneyRefID.SelectMany(j => paxJourneyFightInfos[j]).ToArray()
					)
				)
				.SelectMany(
					x => x.AlternativeAncillaryProductKeys.Select(
						keys => new MappedAncillary(keys, x.FlightInfos)
					)
				)
		);
	}

	private static bool HasQuantity(
		IReadOnlyDictionary<string, BaggageAllowanceType> baggageAllowanceDictionary, 
		Offer1TypeBaggageAllowance baggageAllowance)
	{
		return baggageAllowanceDictionary[baggageAllowance.BaggageAllowanceRefID]
			.PieceAllowance
			.Any(x => x.TotalQty.Value > 0);
	}

	private bool PaxMatches(
		Offer1Type offer, 
		Offer1TypeBaggageAllowance baggageAllowance)
	{
		return offer
			.OfferItem
			.SelectMany(x => x.FareDetail.SelectMany(fd => fd.PaxRefID))
			.Distinct()
			.OrderBy(x => x)
			.SequenceEqual(baggageAllowance.PaxRefID.OrderBy(x => x));
	}

	private IReadOnlyList<CabinType> ResolveCabinTypesPerSegment(
		Offer1Type offer,
		IReadOnlyDictionary<string, PriceClassType> priceClassDictionary,
		IReadOnlyDictionary<string, PaxJourneyType> paxJourneyDictionary)
	{
		return offer
			.JourneyOverview
			.JourneyPriceClass
			.SelectMany(
				x =>
					paxJourneyDictionary[x.PaxJourneyRefID]
						.PaxSegmentRefID
						.Select(
							_ => cabinTypeResolver
								.Resolve(
									new CabinTypeRaw(
										priceClassDictionary[x.PriceClassRefID]
											.CabinType
											.Single()
											.CabinTypeName
									)
								)
						)
			)
			.ToArray();
	}
}