using Copilot.Source.ApiClients;
using Copilot.Sources.Provider1.ApiFlows.Responses;
using Copilot.Sources.Provider1.Parameters;
using Copilot.Sources.Ndc.Contracts.v18._2.Models.AirShoppingRequest;
using Copilot.Sources.Ndc.Contracts.v18._2.Models.AirShoppingResponse;
using System;
using System.Threading.Tasks;

namespace Copilot.Sources.Provider1.ApiFlows;

public class AllOffersForOptimizationFlow(
	IApiClientFlow<
		AllOffersForOptimizationParameter,
		IATA_AirShoppingRQ,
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