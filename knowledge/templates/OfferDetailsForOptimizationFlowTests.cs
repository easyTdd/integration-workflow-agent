using FluentAssertions;
using Copilot.CommonDataHolders;
using Copilot.CommonDataHolders.Parameters.Engine.Internal;
using Copilot.Source.ApiClients;
using Copilot.Sources.<SourceName>.ApiFlows;
using Copilot.Sources.<SourceName>.ApiFlows.Responses;
using Copilot.Sources.<SourceName>.Models.Optimization;
using Copilot.Sources.<SourceName>.Parameters;
using Copilot.Sources.<SourceName>.Services.OfferDetails.Raw;
using Copilot.Sources.<SourceName>.Services.Optimization;
using Copilot.Test.Builders.Sources.<SourceName>.Parameters;
using Copilot.Test.Mocks.CommonDataHolders;
using Copilot.Test.Mocks.External;
using Copilot.Test.Mocks.Source.ApiClients;

namespace Copilot.Sources.<SourceName>.UnitTest.ApiFlows;

	[TestClass]
	public class OfferDetailsForOptimizationFlowTests
	{
        // Here every property from OfferDetailsForOptimizationParameter that is used to create 
        // OfferPriceRequestRaw should have a corresponding field in the test class, and should be set in 
        // TestInitialize method. 
        // Then in IsExpectedParameter method, the properties of parameterFromMock should be compared with these 
        // fields to make sure that OfferPriceRequestConverter is working correctly.
		// private string offerIdInParameter;
		// private string offerItemIdInParameter;
		// private string ownerCodeInParameter;
		// private int[] personAgesInParameter;
		private Guid searchIdInParameter;
		private OfferDetailsForOptimizationParameter parameter;
		private IRestClient restClient;

		private TResponse offerPriceClientFlowResponse;

		private ApiClientFlowMock<
			OfferPriceRequestRaw,
			TRequest,
			TResponse> offerPriceClientFlowMock;

	[TestInitialize]
		public void TestInitialize()
		{
            // Here are examples of how the fields should be set, the actual fields and their values depend on 
            // the implementation of OfferDetailsForOptimizationParameter and OfferPriceRequestConverter in the current 
            // source/provider.
			// offerIdInParameter = "xxx-yyy";
			// offerItemIdInParameter = "xxx-yyy-zzz";
			// ownerCodeInParameter = "P2";
			// personAgesInParameter = [38, 30, 9, 0];
			searchIdInParameter = Guid.Parse("b3b6a8e2-1c2d-4e5f-9a7b-2c3d4e5f6a7b");

			parameter = OfferDetailsForOptimizationParameterBuilder
				.Default()
                // Here every property from OfferDetailsForOptimizationParameter that is used to create OfferPriceRequestRaw should be set in the builder. 
                // The actual properties depend on the implementation of OfferDetailsForOptimizationParameter and OfferPriceRequestConverter in the current source/provider. Example: 
				// .WithPersonParameters(() => personAgesInParameter.Select(x => new PersonParameter(x)).ToArray())
				// .WithOfferIdentifier(() => new OfferIdentifier(offerIdInParameter, offerItemIdInParameter, ownerCodeInParameter))
				.WithTransactionDetails(() => new TransactionDetails(searchIdInParameter));

			restClient = RestClientMock.Create().Object;

			offerPriceClientFlowResponse = new TResponse();

			offerPriceClientFlowMock = ApiClientFlowMock<
					OfferPriceRequestRaw,
					TRequest,
					TResponse>
				.Create()
				.SetupCallAsync(
					() => offerPriceClientFlowResponse,
					restClientFromMock => restClientFromMock == restClient,
					IsExpectedParameter
				);
		}

		[TestMethod]
		public async Task CallAsyncThrowsArgumentExceptionWhenParameterIsNotValid()
		{
			parameter = null;

			Func<Task> act = CallCallAsync;

			await act
				.Should()
				.ThrowAsync<ArgumentException>();
		}

		[TestMethod]
		public async Task CallAsyncThrowsArgumentExceptionWhenRestClientIsNotValid()
		{
			restClient = null;

			Func<Task> act = CallCallAsync;

			await act
				.Should()
				.ThrowAsync<ArgumentException>();
		}

		[TestMethod]
		public async Task ResultContainsResponseFromOfferPriceClientFlowCall()
		{
			var result = await CallCallAsync();

			result
				.Should()
				.NotBeNull();

			result
				.OfferPriceResponse
				.Should()
				.NotBeNull();

			result
				.OfferPriceResponse
				.Should()
				.Be(offerPriceClientFlowResponse);
		}

		private bool IsExpectedParameter(OfferPriceRequestRaw parameterFromMock)
		{
            // Here every property of parameterFromMock should be compared with corresponding value in OfferDetailsForOptimizationParameter
            // Example bellow:
			// if (!parameterFromMock
			// 	.PersonParameters
			// 	.Select(x => x.AgeInYears)
			// 	.OrderByDescending(x => x)
			// 	.SequenceEqual(personAgesInParameter))
			// {
			// 	return false;
			// }

			// if (parameterFromMock.OfferId != offerIdInParameter)
			// {
			// 	return false;
			// }

			// if (parameterFromMock.OwnerCode != ownerCodeInParameter)
			// {
			// 	return false;
			// }

			// if (parameterFromMock.SearchId != searchIdInParameter)
			// {
			// 	return false;
			// }

			return true;
		}

		private async Task<OfferDetailsForOptimizationFlowResponse> CallCallAsync()
		{
			var sut = Create();

			return await sut
				.CallAsync(
					parameter,
					restClient
				);
		}

		private OfferDetailsForOptimizationFlow Create()
		{
			return new OfferDetailsForOptimizationFlow(
				offerPriceClientFlowMock.Object
			);
		}
	}