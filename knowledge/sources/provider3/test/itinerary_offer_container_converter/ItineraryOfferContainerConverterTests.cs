using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Copilot.CommonDataHolders.Parameters.Engine.Internal;
using Copilot.CommonDataHolders.Results.TransportEvent;
using Copilot.Source.Parameters;
using Copilot.Source.Services;
using Copilot.Sources.Provider3.ApiFlows.Responses;
using Copilot.Sources.Provider3.Models;
using Copilot.Sources.Provider3.Parameters;
using Copilot.Sources.Provider3.Services.Common.Models;
using Copilot.Sources.Provider3.Services.Optimization;
using Copilot.Test.Builders.CommonDataHolders.Results.TransportEvent;
using Copilot.Test.Builders.CommonDataHoldersLib.Results.TransportEvent;
using Copilot.Test.Builders.Sources.Provider3.Parameters;
using Copilot.Test.Mocks.CommonDataHolders;
using Copilot.Sources.Provider3.UnitTest.Services.Optimization.TestCases.ItineraryOfferContainerConverterTests;

namespace Copilot.Sources.Provider3.UnitTest.Services.Optimization
{
	[TestClass]
	public class ItineraryOfferContainerConverterTests
	{
		private Func<ResultRaw<OfferDetailsForOptimizationParameter, OfferDetailsForOptimizationFlowResponse>> rawBuilder;
		private Itinerary itineraryInOfferPriceFlowResponseConverterResult;
		private CommonDataHolders.Results.TransportEvent.Offer offerContainerInOfferPriceFlowResponseConverterResult;

		private DomainConverterMock<
			ResultRaw<OfferPriceFlowResponseConverterParameter<ExternalPricingReference>, OfferPriceFlowResponse>,
			ItineraryOffersContainerSet> offerPriceFlowResponseConverterMock;

		private IATA_OfferPriceRS offerPriceResponseInRaw;
		private ExternalPricingReference externalPricingReferenceInRaw;
		private string currencyCodeInRaw;
		private List<IPersonParameter> personParametersInRaw;
		private TripDirection tripDirectionInRaw;

		[TestInitialize]
		public void TestInitialize()
		{
			externalPricingReferenceInRaw = new ExternalPricingReference(
				"offerId",
				"offerItemId",
				"owner"
			);
			currencyCodeInRaw = "EUR";
			personParametersInRaw =
			[
				PersonParameter.DefaultAdult,
				PersonParameter.DefaultAdult,
				PersonParameter.DefaultChild,
				PersonParameter.DefaultInfant
			];
			tripDirectionInRaw = TripDirection.Inbound;
			offerPriceResponseInRaw = new IATA_OfferPriceRS();

			rawBuilder = () =>
				new ResultRaw<OfferDetailsForOptimizationParameter, OfferDetailsForOptimizationFlowResponse>(
					OfferDetailsForOptimizationParameterBuilder
						.Default()
						.WithExternalPricingReference(() => externalPricingReferenceInRaw)
						.WithCurrencyCode(() => currencyCodeInRaw)
						.WithPersonParameters(() => personParametersInRaw)
						.WithTripDirection(() => tripDirectionInRaw),
					new OfferDetailsForOptimizationFlowResponse(offerPriceResponseInRaw)
				);

			itineraryInOfferPriceFlowResponseConverterResult = ItineraryBuilder.TwoWay();
			offerContainerInOfferPriceFlowResponseConverterResult = OfferBuilder.Default();

			offerPriceFlowResponseConverterMock = DomainConverterMock<
					ResultRaw<OfferPriceFlowResponseConverterParameter<ExternalPricingReference>, OfferPriceFlowResponse>,
					ItineraryOffersContainerSet>
				.Create()
				.SetupConvert(
					() => new ItineraryOffersContainerSet(
						CommonDataHolders.Source.Provider1,
						[
							new ItineraryOffersContainer(
								itineraryInOfferPriceFlowResponseConverterResult,
								[ offerContainerInOfferPriceFlowResponseConverterResult ]
							)
						]
					)
				);
		}

		[TestMethod]
		public void ConvertThrowsArgumentExceptionWhenRawIsNotValid()
		{
			rawBuilder = () => new ResultRaw<
				OfferDetailsForOptimizationParameter,
				OfferDetailsForOptimizationFlowResponse>();

			Action act = () => CallConvert();

			act
				.Should()
				.Throw<ArgumentException>();
		}

		[TestMethod]
		public void CallsOfferPriceFlowResponseConverter()
		{
			CallConvert();

			offerPriceFlowResponseConverterMock
				.VerifyConvert(
					IsRaw,
					Times.Once
				);

			offerPriceFlowResponseConverterMock
				.VerifyNoOtherCalls();
		}

		private bool IsRaw(ResultRaw<OfferPriceFlowResponseConverterParameter<ExternalPricingReference>, OfferPriceFlowResponse> fromMock)
		{
			if (fromMock.Response.OfferPriceResponse != offerPriceResponseInRaw)
			{
				return false;
			}

			if (!fromMock.SourceParameter.OriginalExternalPricingReference.Equals(externalPricingReferenceInRaw))
			{
				return false;
			}

			if (fromMock.SourceParameter.CurrencyCode != currencyCodeInRaw)
			{
				return false;
			}

			if (!fromMock.SourceParameter.PersonParameters.SequenceEqual(personParametersInRaw))
			{
				return false;
			}

			if (fromMock.SourceParameter.TripDirection != tripDirectionInRaw)
			{
				return false;
			}

			return true;
		}

		[TestMethod]
		public void ReturnsItineraryOffersContainerFromOfferPriceFlowResponseConverter()
		{
			var result = CallConvert();

			result
				.Should()
				.NotBeNull();

			result
				.Itinerary
				.Should()
				.BeEquivalentTo(itineraryInOfferPriceFlowResponseConverterResult);

			result
				.Offer
				.Should()
				.Be(offerContainerInOfferPriceFlowResponseConverterResult);
		}

		[TestMethod]
		[DynamicData(
			nameof(FailsWhenOfferPriceFlowResponseConverterReturnsUnexpectedResultCases.GetTestCases),
			typeof(FailsWhenOfferPriceFlowResponseConverterReturnsUnexpectedResultCases),
			DynamicDataSourceType.Method,
			DynamicDataDisplayName = nameof(FailsWhenOfferPriceFlowResponseConverterReturnsUnexpectedResultCases.GetDisplayName),
			DynamicDataDisplayNameDeclaringType = typeof(FailsWhenOfferPriceFlowResponseConverterReturnsUnexpectedResultCases))]
		public void FailsWhenOfferPriceFlowResponseConverterReturnsUnexpectedResult(
			string caseName,
			ItineraryOffersContainerSet offerPriceFlowResponseConverterResult)
		{
			offerPriceFlowResponseConverterMock
				.SetupConvert(() => offerPriceFlowResponseConverterResult);

			Action act = () => CallConvert();

			act
				.Should()
				.Throw<InvalidOperationException>();
		}

		private ItineraryOfferContainer CallConvert()
		{
			var sut = Create();

			return sut
				.Convert(
					rawBuilder()
				);
		}

		private ItineraryOfferContainerConverter Create()
		{
			return new ItineraryOfferContainerConverter(
				offerPriceFlowResponseConverterMock.Object
			);
		}
	}
}