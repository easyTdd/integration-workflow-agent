using Copilot.Source.ApiClients;
using Copilot.Sources.Provider1.ApiFlows.Responses;
using Copilot.Sources.Provider1.Parameters;
using Copilot.Sources.Provider1.Services.OfferDetails.Raw;
using Copilot.Sources.Ndc.Contracts.v18._2.Models.OfferPriceRequest;
using Copilot.Sources.Ndc.Contracts.v18._2.Models.OfferPriceResponse;
using System;
using System.Threading.Tasks;

namespace Copilot.Sources.Provider1.ApiFlows;

public class OfferDetailsForOptimizationFlow(
	IApiClientFlow<
		OfferPriceRequestRaw,
		IATA_OfferPriceRQ,
		IATA_OfferPriceRS> offerPriceClientFlow)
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
				parameter.OfferIdentifier.Owner,
				parameter.PersonParameters,
				parameter.TransactionDetails.SearchId,
				false
			)
		);

		return new OfferDetailsForOptimizationFlowResponse(response);
	}
}