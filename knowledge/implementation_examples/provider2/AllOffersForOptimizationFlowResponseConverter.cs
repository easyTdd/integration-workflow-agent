using MrOrange.Framework;
using MrOrange.Framework.Monetary;
using Copilot.CommonDataHolders;
using Copilot.CommonDataHolders.Geographics.IATA;
using Copilot.CommonDataHolders.Results.TransportEvent;
using Copilot.CommonDataHolders.Results.TransportEvent.Air;
using Copilot.Source.Optimization.Models;
using Copilot.Source.Services;
using Copilot.Sources.Ndc.Contracts.v24._1.Models.CommonTypes;
using Copilot.Sources.Provider2.ApiFlows.Responses;
using Copilot.Sources.Provider2.Models.Optimization;
using Copilot.Sources.Provider2.Parameters;
using Copilot.Sources.Provider2.Services.Common.Models;
using Copilot.Utility.Results;
using System;
using System.Collections.Generic;
using System.Linq;
using BaggageAllowanceType = Copilot.Sources.Ndc.Contracts.v24._1.Models.CommonTypes.BaggageAllowanceType;
using DatedMarketingSegmentType = Copilot.Sources.Ndc.Contracts.v24._1.Models.CommonTypes.DatedMarketingSegmentType;

namespace Copilot.Sources.Provider2.Services.Optimization;

[ScopedLifecycle]
public class AllOffersForOptimizationFlowResponseConverter(
	IResolver<CabinTypeRaw, CabinType> cabinTypeResolver,
	IExchangeRateProvider exchangeRateProvider,
	IResolver<
		AlternativeAncillaryProductKeysListRaw,
		IReadOnlyList<AlternativeAncillaryProductKeys>> alternativeAncillaryProductKeysListResolver)
	: IDomainConverter<
		ResultRaw<AllOffersForOptimizationParameter, AllOffersForOptimizationFlowResponse>,
		IReadOnlyList<OfferForOptimization<OfferIdentifier>>
	>
{
	private const int CheckedBagWeightThresholdInKg = 20;
	private const string CheckedBagTypeCode = "Checked";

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

		if (IsResponseEmpty(raw))
		{
			return Array.Empty<OfferForOptimization<OfferIdentifier>>();
		}

		var airShoppingResponse = raw
			.Response
			.AirShoppingResponse
			.Response;

		var dataLists = airShoppingResponse
			.DataLists;
		
		var signaturesPerJourney = ResolveSignaturesPerJourney(dataLists);
		var cabinTypesPerPriceClass = ResolveCabinTypesPerPriceClass(dataLists);
		var baggageAllowanceMap = ResolveBaggageAllowanceMap(dataLists);
		var alternativeAncillaryProductKeysPerBaggageAllowance = ResolveAlternativeAncillaryProductKeysPerBaggageAllowance(
			baggageAllowanceMap,
			raw.SourceParameter.BaggageAllowanceAirAncillaryProductKeyMap
		);

		var relevantOffers = airShoppingResponse
			.OffersGroup
			.CarrierOffers
			.SelectMany(x => x.Offer)
			.Where(
				x => ResolveOfferRouteSignature(x, signaturesPerJourney)
					== raw.SourceParameter.SearchCriteria.RouteSignature
			)
			.ToArray();

		var flightInfoPerSegment = ResolveFlightInfoPerSegment(
			relevantOffers,
			dataLists,
			raw
				.SourceParameter
				.SearchCriteria
				.TripDirection
		);

		return relevantOffers
			.Select(
				x => CreateOfferForOptimization(
					x, 
					raw,
					cabinTypesPerPriceClass,
					baggageAllowanceMap,
					alternativeAncillaryProductKeysPerBaggageAllowance,
					flightInfoPerSegment
				)
			)
			.ToArray();
	}

	private static bool IsResponseEmpty(ResultRaw<AllOffersForOptimizationParameter, AllOffersForOptimizationFlowResponse> raw)
	{
		return raw
			.Response
			.AirShoppingResponse
			.Response == null;
	}

	private IReadOnlyDictionary<string, string> ResolveSignaturesPerJourney(DataListsType dataLists)
	{
		var marketingSegmentMap = dataLists
			.DatedMarketingSegmentList
			.ToDictionary(
				x => x.DatedMarketingSegmentId,
				x => x
			);

		var signaturesPerSegment = dataLists
			.PaxSegmentList
			.ToDictionary(
				x => x.PaxSegmentId,
				x => ResolveSegmentSignature(x, marketingSegmentMap)
			);

		return dataLists
			.PaxJourneyList
			.ToDictionary(
				x => x.PaxJourneyId,
				journey => string.Join(
					"/",
					journey
						.PaxSegmentRefId
						.Select(paxSegmentRef => signaturesPerSegment[paxSegmentRef])
				)
			);
	}

	private string ResolveSegmentSignature(
		PaxSegmentType paxSegment,
		Dictionary<string, DatedMarketingSegmentType> marketingSegmentMap)
	{
		var marketingSegment = marketingSegmentMap[paxSegment.DatedMarketingSegmentRefId];

		return SegmentSignatureResolver
			.Resolve(
				marketingSegment.Dep.IataLocationCode,
				marketingSegment.Arrival.IataLocationCode,
				marketingSegment.CarrierDesigCode,
				marketingSegment.MarketingCarrierFlightNumberText
			);
	}

	private Dictionary<string, CabinType> ResolveCabinTypesPerPriceClass(DataListsType dataLists)
	{
		return dataLists
			.PriceClassList
			.ToDictionary(
				x => x.PriceClassId,
				x => cabinTypeResolver.Resolve(
					new CabinTypeRaw(x.CabinType.Single().CabinTypeName)
				)
			);
	}

	private IReadOnlyDictionary<string, BaggageAllowanceType> ResolveBaggageAllowanceMap(DataListsType dataLists)
	{
		return dataLists
			.BaggageAllowanceList
			.ToDictionary(
				x => x.BaggageAllowanceId,
				x => x
			);
	}
	private IReadOnlyDictionary<string, IReadOnlyList<AlternativeAncillaryProductKeys>>
		ResolveAlternativeAncillaryProductKeysPerBaggageAllowance(
			IReadOnlyDictionary<string, BaggageAllowanceType> baggageAllowanceDictionary,
			IReadOnlyDictionary<string, string> baggageAllowanceAirAncillaryProductKeyMap)
	{
		return baggageAllowanceDictionary
			.ToDictionary(
				x => x.Key,
				x => alternativeAncillaryProductKeysListResolver
					.Resolve(
						new AlternativeAncillaryProductKeysListRaw(
							x.Value.TypeCode.ToString(),
							baggageAllowanceAirAncillaryProductKeyMap
						)
					)
			);
	}

	private string ResolveOfferRouteSignature(
		NewOfferType offer, 
		IReadOnlyDictionary<string, string> signaturesPerJourney)
	{
		return string
			.Join(
				"/",
				offer
					.JourneyOverview
					.JourneyPriceClass
					.Select(x => signaturesPerJourney[x.PaxJourneyRefId])
			);
	}

	private IReadOnlyDictionary<string, FlightInfo> ResolveFlightInfoPerSegment(
		IEnumerable<NewOfferType> relevantOffers,
		DataListsType dataLists,
		TripDirection searchCriteriaTripDirection)
	{
		var paxJourneyMap = ResolvePaxJourneyMap(dataLists);
		var paxSegmentMap = ResolveSegmentMap(dataLists);
		var marketingSegmentMap = ResolveMarketingSegmentMap(dataLists);
		var operatingSegmentMap = ResolveOperatingSegmentMap(dataLists);
		var operatingLegMap = ResolveOperatingLegMap(dataLists);

		var relevantPaxJourneys = relevantOffers
			.SelectMany(
				x => x
					.JourneyOverview
					.JourneyPriceClass
					.Select(
						(y, index) =>
						(
							y.PaxJourneyRefId,
							SegmentGroup: searchCriteriaTripDirection == TripDirection.RoundTrip 
								? index + 1 
								: (int)searchCriteriaTripDirection
						)
					)
			)
			.Distinct();

		return relevantPaxJourneys
			.SelectMany(
				x => paxJourneyMap[x.PaxJourneyRefId]
					.PaxSegmentRefId
					.Select(
						s =>
						{
							var marketingSegment = marketingSegmentMap[paxSegmentMap[s].DatedMarketingSegmentRefId];
							var operatingSegment = operatingSegmentMap[marketingSegment.DatedOperatingSegmentRefId];
							var operatingLeg = operatingLegMap[operatingSegment.DatedOperatingLegRefId.Single()];

							return (
								SegmentId: s,
								FlightInfo: new FlightInfo(
									new Airport(new IATACode(marketingSegment.Dep.IataLocationCode)),
									new Airport(new IATACode(marketingSegment.Arrival.IataLocationCode)),
									marketingSegment.Dep.AircraftScheduledDateTime,
									new Airline(marketingSegment.CarrierDesigCode),
									new Airline(operatingSegment.CarrierDesigCode),
									marketingSegment.MarketingCarrierFlightNumberText,
									new Aircraft(operatingLeg.IataAircraftType.IataAircraftTypeCode),
									x.SegmentGroup
								)
							);
						}
					)
			)
			.ToDictionary(
				x => x.SegmentId,
				x => x.FlightInfo
			);
	}

	private IReadOnlyDictionary<string, PaxJourneyType> ResolvePaxJourneyMap(DataListsType dataLists)
	{
		return dataLists
			.PaxJourneyList
			.ToDictionary(
				x => x.PaxJourneyId,
				x => x
			);
	}

	private IReadOnlyDictionary<string, PaxSegmentType> ResolveSegmentMap(DataListsType dataLists)
	{
		return dataLists
			.PaxSegmentList
			.ToDictionary(
				x => x.PaxSegmentId,
				x => x
			);
	}

	private IReadOnlyDictionary<string, DatedMarketingSegmentType> ResolveMarketingSegmentMap(DataListsType dataLists)
	{
		return dataLists
			.DatedMarketingSegmentList
			.ToDictionary(
				x => x.DatedMarketingSegmentId,
				x => x
			);
	}

	private IReadOnlyDictionary<string, DatedOperatingSegmentType> ResolveOperatingSegmentMap(DataListsType dataLists)
	{
		return dataLists
			.DatedOperatingSegmentList
			.ToDictionary(
				x => x.DatedOperatingSegmentId,
				x => x
			);
	}

	private IReadOnlyDictionary<string, DatedOperatingLegType> ResolveOperatingLegMap(DataListsType dataLists)
	{
		return dataLists
			.DatedOperatingLegList
			.ToDictionary(
				x => x.DatedOperatingLegId,
				x => x
			);
	}

	private OfferForOptimization<OfferIdentifier> CreateOfferForOptimization(
		NewOfferType offer,
		ResultRaw<AllOffersForOptimizationParameter, AllOffersForOptimizationFlowResponse> raw,
		Dictionary<string, CabinType> cabinTypesPerPriceClass,
		IReadOnlyDictionary<string, BaggageAllowanceType> baggageAllowanceMap,
		IReadOnlyDictionary<string, IReadOnlyList<AlternativeAncillaryProductKeys>> alternativeAncillaryProductKeysPerBaggageAllowance,
		IReadOnlyDictionary<string, FlightInfo> flightInfoPerSegment)
	{
		var offerItem = offer.OfferItem.Single();

		return new OfferForOptimization<OfferIdentifier>(
			new OfferIdentifier(
				offer.OfferId,
				offerItem.OfferItemId,
				offer.OwnerCode
			),
			ResolvePrice(
				offerItem, 
				raw.SourceParameter.SearchCriteria.CurrencyCode
			),
			ResolveMappedAncillaries(
				offer,
				baggageAllowanceMap,
				flightInfoPerSegment,
				alternativeAncillaryProductKeysPerBaggageAllowance
			),
			ResolveCabinTypes(offer, cabinTypesPerPriceClass),
			raw.SourceParameter.TransactionDetails.SearchId
		);
	}

	private Money ResolvePrice(
		NewOfferItemType offerItem,
		string posCurrencyCode)
	{
		var totalAmount = offerItem.Price.TotalAmount;
		var exchangeRate = ResolveRate(totalAmount.CurCode, posCurrencyCode);

		return exchangeRate.Convert(
			new Money(
				totalAmount.CurCode,
				totalAmount.Value
			)
		);
	}

	private ExchangeRate ResolveRate(
		string fromCurrencyCode,
		string toCurrencyCode)
	{
		if (fromCurrencyCode == toCurrencyCode)
		{
			return new ExchangeRate(
				fromCurrencyCode,
				toCurrencyCode,
				1
			);
		}

		return exchangeRateProvider
			.Get(
				fromCurrencyCode, 
				toCurrencyCode
			);
	}

	private IMappedAncillaries ResolveMappedAncillaries(
		NewOfferType offer,
		IReadOnlyDictionary<string, BaggageAllowanceType> baggageAllowanceDictionary,
		IReadOnlyDictionary<string, FlightInfo> flightInfoPerSegment,
		IReadOnlyDictionary<string, IReadOnlyList<AlternativeAncillaryProductKeys>> alternativeAncillaryProductKeysPerBaggageAllowance)
	{
		return new MappedAncillaries(
			offer
				.BaggageAssociations
				.Where(x => HasWeight(baggageAllowanceDictionary, x))
				.Where(x => PaxMatches(offer, x))
				.Select(
					x => (
						AlternativeAncillaryProductKeys: alternativeAncillaryProductKeysPerBaggageAllowance[
							x.BaggageAllowanceRefId.Single()],
						FlightInfos: x
							.OfferFlightAssociations
							.PaxSegmentReferences
							.Select(ps => flightInfoPerSegment[ps])
							.ToArray()
					)
				)
				.SelectMany(
					x => x
						.AlternativeAncillaryProductKeys
						.Select(
							keys => new MappedAncillary(keys, x.FlightInfos)
						)
				)
		);
	}

	private static bool HasWeight(
		IReadOnlyDictionary<string, BaggageAllowanceType> baggageAllowanceDictionary,
		BaggageAssociationsType baggageAssociation)
	{
		var baggageAllowance = baggageAllowanceDictionary[baggageAssociation.BaggageAllowanceRefId.Single()];
		var bagWeightThreshold = 0;

		if (baggageAllowance.TypeCode == CheckedBagTypeCode)
		{
			bagWeightThreshold = CheckedBagWeightThresholdInKg;
		}

		return baggageAllowance
			.WeightAllowance
			.Any(x => x.MaximumWeightMeasure > bagWeightThreshold);
	}

	private bool PaxMatches(
		NewOfferType offer,
		BaggageAssociationsType baggageAssociation)
	{
		return offer
			.PtcOfferParameters
			.SelectMany(x => x.PaxRefId)
			.Distinct()
			.OrderBy(x => x)
			.SequenceEqual(baggageAssociation.PaxRefId.OrderBy(x => x));
	}

	private static IReadOnlyList<CabinType> ResolveCabinTypes(
		NewOfferType offer, 
		Dictionary<string, CabinType> cabinTypesPerPriceClass)
	{
		return offer
			.JourneyOverview
			.JourneyPriceClass
			.Select(x => cabinTypesPerPriceClass[x.PriceClassRefId])
			.ToArray();
	}
}