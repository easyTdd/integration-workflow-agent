using MrOrange.Framework;
using Copilot.CommonDataHolders;
using Copilot.CommonDataHolders.Results.TransportEvent;
using Copilot.Source.Parameters;
using Copilot.Source.Services;
using Copilot.Sources.Provider2.ApiFlows.Responses;
using Copilot.Sources.Provider2.Parameters;
using Copilot.Sources.Provider2.Services.Common.Models;
using System;
using System.Linq;

namespace Copilot.Sources.Provider2.Services.Optimization;

[ScopedLifecycle]
public class ItineraryOfferContainerConverter(
	IDomainConverter<
		ResultRaw<OfferPriceFlowResponseConverterParameter<ExternalPricingReference>, OfferPriceFlowResponse>,
		ItineraryOffersContainerSet> offerPriceFlowResponseConverter)
	: IDomainConverter<
		ResultRaw<OfferDetailsForOptimizationParameter, OfferDetailsForOptimizationFlowResponse>,
		ItineraryOfferContainer
	>
{
	public ItineraryOfferContainer Convert(
		ResultRaw<OfferDetailsForOptimizationParameter, OfferDetailsForOptimizationFlowResponse> raw)
	{
		if (raw.Response == null || raw.SourceParameter == null)
		{
			throw new ArgumentException(nameof(raw));
		}

		var itineraryOffersContainer = offerPriceFlowResponseConverter
			.Convert(
				new ResultRaw<OfferPriceFlowResponseConverterParameter<ExternalPricingReference>, OfferPriceFlowResponse>(
					new OfferPriceFlowResponseConverterParameter<ExternalPricingReference>(
						new ExternalPricingReference(
								raw.SourceParameter.OfferIdentifier.OfferId,
								raw.SourceParameter.OfferIdentifier.OfferItemId,
								raw.SourceParameter.OfferIdentifier.OwnerCode
							),
						raw.SourceParameter.PersonParameters,
						raw.SourceParameter.CurrencyCode,
						raw.SourceParameter.TripDirection,
						raw.SourceParameter.TransactionDetails
					),
					new OfferPriceFlowResponse(
						raw.Response.OfferPriceResponse
					)
				)
			);

		return ResolveItineraryOfferContainer(itineraryOffersContainer);
	}

	private static ItineraryOfferContainer ResolveItineraryOfferContainer(ItineraryOffersContainerSet itineraryOffersContainerSet)
	{
		if (itineraryOffersContainerSet == null)
		{
			throw new InvalidOperationException("Expected offerPriceFlowResponseConverter to return ItineraryOffersContainerSet.");
		}

		if (itineraryOffersContainerSet.Count == 0)
		{
			throw new InvalidOperationException("Expected offerPriceFlowResponseConverter to return non-empty ItineraryOffersContainerSet.");
		}

		if (itineraryOffersContainerSet.Count > 1)
		{
			throw new InvalidOperationException("Expected offerPriceFlowResponseConverter to return single ItineraryOffersContainerSet.");
		}

		if (itineraryOffersContainerSet.First().Offers.Count > 1)
		{
			throw new InvalidOperationException("Expected offerPriceFlowResponseConverter to return single Offer in ItineraryOffersContainerSet.");
		}

		return new ItineraryOfferContainer(
			itineraryOffersContainerSet.Single().Itinerary,
			itineraryOffersContainerSet.Single().Offers.First()
		);
	}
}