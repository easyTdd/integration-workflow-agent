using Copilot.Source.ApiClients;
using Copilot.Sources.Ndc.Contracts.v24._1.Models.AirShoppingRequest;
using Copilot.Sources.Ndc.Contracts.v24._1.Models.AirShoppingResponse;
using Copilot.Sources.Ndc.Contracts.v24._1.Models.ShopRequest;
using Copilot.Sources.Provider2.ApiFlows.Responses;
using Copilot.Sources.Provider2.Parameters;
using System;
using System.Threading.Tasks;

namespace Copilot.Sources.Provider2.ApiFlows;

public class AllOffersForOptimizationFlow(
	IApiClientFlow<
		AllOffersForOptimizationParameter,
		IATA_ShopRQ,
		IATA_AirShoppingRS> airShoppingClientFlow)
	: IApiFlow<
		AllOffersForOptimizationParameter,
		AllOffersForOptimizationFlowResponse
	>
{
	public async Task<AllOffersForOptimizationFlowResponse> CallAsync(
		AllOffersForOptimizationParameter parameter,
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

		var response = await airShoppingClientFlow
			.CallAsync(
				restClient,
				parameter
			);

		return new AllOffersForOptimizationFlowResponse(response);
	}
}