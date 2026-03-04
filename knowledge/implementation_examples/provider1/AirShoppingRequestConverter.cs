using Copilot.CommonDataHolders;
using Copilot.CommonDataHolders.Persons;
using Copilot.Sources.Provider1.Parameters;
using Copilot.Sources.Provider1.Services.Common.Models;
using Copilot.Sources.Ndc.Contracts.v18._2.Models;
using Copilot.Sources.Ndc.Contracts.v18._2.Models.AirShoppingRequest;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Copilot.Sources.Provider1.Services.Optimization;

public class AirShoppingRequestConverter(IResolver<CabinTypeNameRaw, string> cabinTypeNameResolver) 
	: IDomainConverter<AllOffersForOptimizationParameter, IATA_AirShoppingRQ>
{
	public IATA_AirShoppingRQ Convert(AllOffersForOptimizationParameter parameter)
	{
		if (parameter == null)
		{
			throw new ArgumentNullException(nameof(parameter));
		}

		return new IATA_AirShoppingRQ
		{
			Request = CreateRequest(parameter),
			Party = CreateParty(parameter),
			PayloadAttributes = CreatePayloadAttributes(parameter)
		};
	}

	private RequestType CreateRequest(AllOffersForOptimizationParameter parameter)
	{
		return new RequestType
		{
			ShoppingCriteria = CreateShoppingCriteria(parameter),
			Paxs = CreatePaxs(parameter),
			FlightCriteria = CreateFlightCriteria(parameter)
		};
	}

	private ShoppingCriteriaType CreateShoppingCriteria(AllOffersForOptimizationParameter parameter)
	{
		return new ShoppingCriteriaType
		{
			CabinTypeCriteria = new []
			{
				new CabinTypeType
				{
					CabinTypeName = cabinTypeNameResolver
						.Resolve(
							new CabinTypeNameRaw(parameter.SearchCriteria.CabinType)
						)
				}
			}
		};
	}

	private static PaxType[] CreatePaxs(AllOffersForOptimizationParameter parameter)
	{
		var personCombination = parameter.SearchCriteria.PersonCombination;
		var result = new List<PaxType>();
		var paxIndex = 1;

		void AddPax(string ptc, int count)
		{
			for (var i = 0; i < count; i++)
			{
				result.Add(new PaxType
				{
					PTC = ptc,
					PaxID = $"PAX{paxIndex++}"
				});
			}
		}

		AddPax("ADT", personCombination.GetPassengerCount(PassengerType.Adult));
		AddPax("CHD", personCombination.GetPassengerCount(PassengerType.Child));
		AddPax("INF", personCombination.GetPassengerCount(PassengerType.Infant));

		return result.ToArray();
	}

	private static FlightRequestType CreateFlightCriteria(AllOffersForOptimizationParameter parameter)
	{
		return new FlightRequestType
		{
			Items = CreateOriginDestCriteriaItems(parameter).ToArray()
		};
	}

	private static IEnumerable<object> CreateOriginDestCriteriaItems(AllOffersForOptimizationParameter parameter)
	{
		yield return new OriginDestCriteriaType
		{
			DestArrivalCriteria = new DestArrivalCriteriaType
			{
				IATALocationCode = parameter.SearchCriteria.Destination
			},
			OriginDepCriteria = new OriginDepCriteriaType
			{
				IATALocationCode = parameter.SearchCriteria.Origin,
				Date = parameter.SearchCriteria.DepartureDate
			}
		};

		if(parameter.SearchCriteria.ReturnDate.HasValue)
		{
			yield return new OriginDestCriteriaType
			{
				DestArrivalCriteria = new DestArrivalCriteriaType
				{
					IATALocationCode = parameter.SearchCriteria.ReturnDestination
				},
				OriginDepCriteria = new OriginDepCriteriaType
				{
					IATALocationCode = parameter.SearchCriteria.ReturnOrigin,
					Date = parameter.SearchCriteria.ReturnDate.Value
				}
			};
		}
	}

	private PartyType CreateParty(AllOffersForOptimizationParameter parameter)
	{
		return new PartyType
		{
			Recipient = new RecipientType
			{
				Item = new CarrierType
				{
					AirlineDesigCode = parameter.SearchCriteria.Carrier
				}
			}
		};
	}

	private IATAPayloadStandardAttributesType CreatePayloadAttributes(AllOffersForOptimizationParameter parameter)
	{
		return new IATAPayloadStandardAttributesType
		{
			CorrelationID = parameter
				.TransactionDetails
				.SearchId
				.ToString()
		};
	}
}