using Copilot.CommonDataHolders;
using Copilot.CommonDataHolders.Persons;
using Copilot.CommonDataHolders.Results.TransportEvent;
using Copilot.Source.Optimization.Models;
using Copilot.Sources.Ndc.Contracts.v24._1.Models.CommonTypes;
using Copilot.Sources.Ndc.Contracts.v24._1.Models.ShopRequest;
using Copilot.Sources.Provider2.Parameters;
using Copilot.Sources.Provider2.Services.Common.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Copilot.Sources.Provider2.Services.Optimization;

public class ShopRequestConverter(
	IResolver<CabinTypeCodeRaw, string> cabinTypeCodeResolver) 
	: IDomainConverter<AllOffersForOptimizationParameter, IATA_ShopRQ>
{
	public IATA_ShopRQ Convert(AllOffersForOptimizationParameter parameter)
	{
		if (parameter == null)
		{
			throw new ArgumentNullException(nameof(parameter));
		}

		return new IATA_ShopRQ
		{
			PayloadAttributes = CreatePayloadAttributes(parameter),
			Request = CreateRequest(parameter)
		};
	}

	private IATA_PayloadStandardAttributesType CreatePayloadAttributes(AllOffersForOptimizationParameter parameter) =>
		new()
		{
			CorrelationId = parameter
				.TransactionDetails
				.SearchId
				.ToString()
		};

	private AirShoppingRequestType CreateRequest(AllOffersForOptimizationParameter parameter)
	{
		return new AirShoppingRequestType
		{
			FlightRequest = CreateFlightRequest(parameter),
			PaxList = [..CreatePaxList(parameter.SearchCriteria.PersonCombination)],
			OfferCriteria = CreateOfferCriteria(
				parameter.SearchCriteria.PersonCombination, 
				parameter.YouthSearchAccountCode
			)
		};
	}

	private FlightRequestType CreateFlightRequest(AllOffersForOptimizationParameter parameter)
	{
		return new FlightRequestType
		{ 
			FlightRequestOriginDestinationsCriteria =[..CreateOriginDestCriteria(parameter.SearchCriteria)]
		};
	}

	private IEnumerable<OriginDestCriteriaType> CreateOriginDestCriteria(SearchCriteria searchCriteria)
	{
		yield return CreateOriginDestCriteria(
			searchCriteria.Origin,
			searchCriteria.Destination,
			searchCriteria.DepartureDate,
			searchCriteria.CabinType,
			"OD1"
		);

		if (searchCriteria.ReturnDate != null)
		{
			yield return CreateOriginDestCriteria(
				searchCriteria.ReturnOrigin,
				searchCriteria.ReturnDestination,
				searchCriteria.ReturnDate.Value,
				searchCriteria.CabinType,
				"OD2"
			);
		}
	}

	private OriginDestCriteriaType CreateOriginDestCriteria(
		string origin,
		string destination,
		DateTime departureDate,
		CabinType cabinType,
		string odId)
	{
		return new OriginDestCriteriaType
		{
			OriginDestId = odId,
			OriginDepCriteria = new OriginDepCriteriaType
			{
				IataLocationCode = origin,
				Date = departureDate
			},
			DestArrivalCriteria = new DestArrivalCriteriaType
			{
				IataLocationCode = destination
			},
			CabinType =
			[
				new ShoppingRequestCabinTypeType
				{
					CabinTypeCode = cabinTypeCodeResolver.Resolve(cabinType),
					PrefLevel = new PrefLevelType
					{
						PrefLevelCode = PrefLevelCodeType.Preferred
					}
				}
			]
		};
	}

	private IEnumerable<PaxType> CreatePaxList(IPersonCombination personCombination)
	{
		var adultCount = personCombination.GetPassengerCount(PassengerType.Adult);
		var childCount = personCombination.GetPassengerCount(PassengerType.Child);
		var infantCount = personCombination.GetPassengerCount(PassengerType.Infant);
		var youthCount = personCombination.GetPassengerCount(PassengerType.Youth);

		var index = 1;

		return ProducePaxType("ADT", adultCount)
			.Concat(ProducePaxType("CHD", childCount))
			.Concat(ProducePaxType("INF", infantCount))
			.Concat(ProducePaxType("STU", youthCount));

		IEnumerable<PaxType> ProducePaxType(string ptc, int count)
		{
			for (var i = 0; i < count; i++)
			{
				yield return new PaxType
				{
					PaxId = $"PAX_{index++}",
					Ptc = ptc
				};
			}
		}
	}

	private OfferCriteriaType CreateOfferCriteria(
		IPersonCombination personCombination, 
		string youthSearchAccountCode)
	{
		if (personCombination.GetPassengerCount(PassengerType.Youth) == 0)
		{
			return null;
		}

		if (string.IsNullOrWhiteSpace(youthSearchAccountCode))
		{
			return null;
		}

		return new OfferCriteriaType
		{
			ProgramCriteria =
			[
				new ProgramCriteriaType()
				{
					ProgramOwner = new ProgramOwnerType
					{
						Carrier = new CarrierType
						{
							AirlineDesigCode = "P2"
						}
					},
					ProgramAccount =
					[
						new()
						{
							AccountId = youthSearchAccountCode
						}
					]
				}
			]
		};
	}
}