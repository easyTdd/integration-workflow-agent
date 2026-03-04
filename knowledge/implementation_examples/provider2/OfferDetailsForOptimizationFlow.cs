using Copilot.CommonDataHolders;
using Copilot.Source.ApiClients;
using Copilot.Sources.Ndc.Contracts.v24._1.Models.OfferPriceResponse;
using Copilot.Sources.Ndc.Contracts.v24._1.Models.PriceDetailRequest;
using Copilot.Sources.Provider2.ApiFlows.Responses;
using Copilot.Sources.Provider2.Parameters;
using Copilot.Sources.Provider2.Services.OfferDetails.Raw;
using Copilot.Sources.Provider2.Services.Optimization;
using System;
using System.Threading.Tasks;

namespace Copilot.Sources.Provider2.ApiFlows;

public class OfferDetailsForOptimizationFlow(
	IApiClientFlowWithRetry<OfferPriceRequestRaw, IATA_PriceDetailRQ, IATA_OfferPriceRS> offerPriceClientFlow,
	IResolver<IATA_OfferPriceRS, NeedsOfferPriceRetry> needsOfferPriceRetryResolver)
	: IApiFlow<
		OfferDetailsForOptimizationParameter,
		OfferDetailsForOptimizationFlowResponse>
{
	public async Task<OfferDetailsForOptimizationFlowResponse> CallAsync(
		OfferDetailsForOptimizationParameter parameter,
		IRestClient restClient)
	{
		if (parameter == null)
		{
			throw new ArgumentNullException(nameof(parameter));
		}

		if (restClient == null)
		{
			throw new ArgumentNullException(nameof(restClient));
		}

		var response = await offerPriceClientFlow.CallAsync(
			restClient,
			new OfferPriceRequestRaw(
				parameter.OfferIdentifier.OfferId,
				parameter.OfferIdentifier.OfferItemId,
				parameter.OfferIdentifier.OwnerCode,
				parameter.PersonParameters,
				parameter.TransactionDetails.SearchId
			),
			new RetryOptions<IATA_OfferPriceRS>(
				needsOfferPriceRetryResolver.Resolve,
				1000,
				3
			)
		);

		return new OfferDetailsForOptimizationFlowResponse(response);
	}
}