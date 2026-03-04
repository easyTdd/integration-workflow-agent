using FluentAssertions;
using Copilot.CommonDataHolders;
using Copilot.CommonDataHolders.Parameters.Engine.Internal;
using Copilot.Source.ApiClients;
using Copilot.Sources.Ndc.Contracts.v24._1.Models.OfferPriceResponse;
using Copilot.Sources.Ndc.Contracts.v24._1.Models.PriceDetailRequest;
using Copilot.Sources.Provider2.ApiFlows;
using Copilot.Sources.Provider2.ApiFlows.Responses;
using Copilot.Sources.Provider2.Models.Optimization;
using Copilot.Sources.Provider2.Parameters;
using Copilot.Sources.Provider2.Services.OfferDetails.Raw;
using Copilot.Sources.Provider2.Services.Optimization;
using Copilot.Test.Builders.Sources.Provider2.Parameters;
using Copilot.Test.Mocks.CommonDataHolders;
using Copilot.Test.Mocks.External;
using Copilot.Test.Mocks.Source.ApiClients;

namespace Copilot.Sources.Provider2.UnitTest.ApiFlows;

	[TestClass]
	public class OfferDetailsForOptimizationFlowTests
	{
		private string offerIdInParameter;
		private string offerItemIdInParameter;
		private string ownerCodeInParameter;
		private Guid searchIdInParameter;
		private int[] personAgesInParameter;
		private OfferDetailsForOptimizationParameter parameter;
		private IRestClient restClient;

		private IATA_OfferPriceRS offerPriceClientFlowResponse;

		private ApiClientFlowWithRetryMock<
			OfferPriceRequestRaw,
			IATA_PriceDetailRQ,
			IATA_OfferPriceRS> offerPriceClientFlowMock;

		private ResolverMock<
			IATA_OfferPriceRS, 
			NeedsOfferPriceRetry> needsOfferPriceRetryResolverMock;

	[TestInitialize]
		public void TestInitialize()
		{
			offerIdInParameter = "xxx-yyy";
			offerItemIdInParameter = "xxx-yyy-zzz";
			ownerCodeInParameter = "P2";
			searchIdInParameter = Guid.Parse("b3b6a8e2-1c2d-4e5f-9a7b-2c3d4e5f6a7b");
			personAgesInParameter = [38, 30, 9, 0];

			parameter = OfferDetailsForOptimizationParameterBuilder
				.Default()
				.WithPersonParameters(() => personAgesInParameter.Select(x => new PersonParameter(x)).ToArray())
				.WithOfferIdentifier(() => new OfferIdentifier(offerIdInParameter, offerItemIdInParameter, ownerCodeInParameter))
				.WithTransactionDetails(() => new TransactionDetails(searchIdInParameter));

			restClient = RestClientMock.Create().Object;

			offerPriceClientFlowResponse = new IATA_OfferPriceRS();

			needsOfferPriceRetryResolverMock = ResolverMock<
					IATA_OfferPriceRS,
					NeedsOfferPriceRetry>
				.Create();

			offerPriceClientFlowMock = ApiClientFlowWithRetryMock<
					OfferPriceRequestRaw,
					IATA_PriceDetailRQ,
					IATA_OfferPriceRS>
				.Create()
				.SetupCallAsync(
					() => offerPriceClientFlowResponse,
					restClientFromMock => restClientFromMock == restClient,
					IsExpectedParameter,
					retryOptions => retryOptions.NeedsRetry == needsOfferPriceRetryResolverMock.Object.Resolve
						&& retryOptions.DelayBetweenRetries == 1000
						&& retryOptions.MaxNumberOfRetries == 3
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
			if (!parameterFromMock
				.PersonParameters
				.Select(x => x.AgeInYears)
				.OrderByDescending(x => x)
				.SequenceEqual(personAgesInParameter))
			{
				return false;
			}

			if (parameterFromMock.OfferId != offerIdInParameter)
			{
				return false;
			}

			if (parameterFromMock.OwnerCode != ownerCodeInParameter)
			{
				return false;
			}

			if (parameterFromMock.SearchId != searchIdInParameter)
			{
				return false;
			}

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
				offerPriceClientFlowMock.Object,
				needsOfferPriceRetryResolverMock.Object
			);
		}
	}