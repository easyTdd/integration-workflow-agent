using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MrOrange.Framework.Monetary;
using Copilot.CommonDataHolders;
using Copilot.Source.Optimization;
using Copilot.Source.Optimization.Models;
using Copilot.Source.Services;
using Copilot.Sources.Provider3.ApiFlows.Responses;
using Copilot.Sources.Provider3.Parameters;
using Copilot.Sources.Provider3.Services.Common;
using Copilot.Sources.Provider3.Services.Common.Models;
using Copilot.Sources.Provider3.Services.Optimization;
using Copilot.Sources.Provider3.UnitTest.Services.Optimization.TestCases;
using Copilot.Sources.Provider3.UnitTest.Services.Optimization.TestCases.AllOffersForOptimizationResponseFlowConverterIntegratedTests;
using Copilot.Test.Builders.Source.Optimization.Models;
using Copilot.Test.Builders.Sources.Provider3.Parameters;
using Copilot.Test.Mocks.Framework.Monetary;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VerifyMSTest;

namespace Copilot.Sources.Provider3.UnitTest.Services.Optimization;

[UsesVerify]
[TestClass]
public partial class AllOffersForOptimizationResponseFlowConverterIntegratedTests
{
	private Func<ResultRaw<AllOffersForOptimizationParameter, AllOffersForOptimizationFlowResponse>> rawBuilder;
	private string routeSignatureInRaw = "SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489";
	private string responseResourceNameInRaw = "AirShopping.AllOffers.RoundTrip";
	private string currencyCodeInRaw = "SEK";
	private Dictionary<string, string> baggageAllowanceAirAncillaryProductKeyMapInRaw;
	private readonly Guid searchIdInRaw = Guid.Parse("b7a9c1e2-3f4a-4b2a-9c1e-2d3f4a4b2a9c");
	private ExchangeRateProviderMock exchangeRateProviderMock;

	[TestInitialize]
	public void TestInitialize()
	{
		baggageAllowanceAirAncillaryProductKeyMapInRaw = new Dictionary<string, string>
		{
			["Checked"] = "BAG/XX//800",
			["CarryOn"] = "BAG/XX//900",
		};

		rawBuilder = () =>
			new ResultRaw<AllOffersForOptimizationParameter, AllOffersForOptimizationFlowResponse>(
				AllOffersForOptimizationParameterBuilder
					.Default()
					.WithSearchCriteria(
						() => SearchCriteriaBuilder
							.Default()
							.WithCurrencyCode(() => currencyCodeInRaw)
							.WithRouteSignature(() => routeSignatureInRaw)
					)
					.WithBaggageAllowanceAirAncillaryProductKeyMap(
						() => baggageAllowanceAirAncillaryProductKeyMapInRaw
					)
					.WithTransactionDetails(
						() => new TransactionDetails(searchIdInRaw)
					)
					.Build(),
				new AllOffersForOptimizationFlowResponse(
					TestCaseHelper.DeserializeAirShoppingResponse(responseResourceNameInRaw)
				)
			);

		exchangeRateProviderMock = ExchangeRateProviderMock
			.Create()
			.SetupGet(
				() => new ExchangeRate(
					"SEK",
					"EUR",
					0.1M
				),
				from => from == "SEK",
				to => to == "EUR"
			);
	}

	[TestMethod]
	public void ConvertThrowsArgumentExceptionWhenRawIsNotValid()
	{
		rawBuilder = () => new ResultRaw<AllOffersForOptimizationParameter, AllOffersForOptimizationFlowResponse>();

		Action act = () => CallConvert();

		act
			.Should()
			.Throw<ArgumentException>();
	}

	[TestMethod]
	public void ReturnsEmptyWhenResponseDoesNotHaveAnyResults()
	{
		responseResourceNameInRaw = "AirShopping.AllOffers.Empty";

		var result = CallConvert();

		result
			.Should()
			.NotBeNull()
			.And
			.BeEmpty();
	}

	[TestMethod]
	public void ReturnsEmptyWhenWhenNoOffersAreFoundForProvidedRouteSignature()
	{
		routeSignatureInRaw = "SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|4899";
		responseResourceNameInRaw = "AirShopping.AllOffers.RoundTrip";

		var result = CallConvert();

		result
			.Should()
			.NotBeNull()
			.And
			.BeEmpty();
	}

	[TestMethod]
	public async Task ReturnsExpectedResultForRoundTrip()
	{
		routeSignatureInRaw = "SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489";
		responseResourceNameInRaw = "AirShopping.AllOffers.RoundTrip";

		var result = CallConvert();

		await Verifier
			.Verify(result)
			.IgnoreMember<OfferForOptimization>(x => x.MappedAncillaries)
			.DontScrubGuids();
	}

	[TestMethod]
	public async Task ReturnsExpectedResultForRoundTripWithEurCurrency()
	{
		currencyCodeInRaw = "EUR";
		routeSignatureInRaw = "SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489";
		responseResourceNameInRaw = "AirShopping.AllOffers.RoundTrip";

		var result = CallConvert();

		await Verifier
			.Verify(result)
			.IgnoreMember<OfferForOptimization>("MappedAncillaries")
			.DontScrubGuids();
	}

	[TestMethod]
	[DynamicData(
		nameof(ResultWithMappedAncillariesCoveringExpectedAncillariesCases.GetTestCases),
		typeof(ResultWithMappedAncillariesCoveringExpectedAncillariesCases),
		DynamicDataSourceType.Method,
		DynamicDataDisplayName = nameof(ResultWithMappedAncillariesCoveringExpectedAncillariesCases.GetDisplayName),
		DynamicDataDisplayNameDeclaringType = typeof(ResultWithMappedAncillariesCoveringExpectedAncillariesCases))]
	public void ReturnsResultWithMappedAncillariesCoveringExpectedAncillaries(
		string caseName,
		string responseResourceName,
		string routeSignature,
		string offerId,
		Dictionary<string, string> baggageAllowanceAirAncillaryProductKeyMap,
		IReadOnlyList<Ancillary> ancillariesToCover)
	{
		routeSignatureInRaw = routeSignature;
		responseResourceNameInRaw = responseResourceName;
		baggageAllowanceAirAncillaryProductKeyMapInRaw = baggageAllowanceAirAncillaryProductKeyMap;

		var result = CallConvert();

		var offer = result
			.Single(x => x.OfferIdentifier.OfferId == offerId);

		offer
			.MappedAncillaries
			.Covers(ancillariesToCover)
			.Should()
			.BeTrue();
	}

	[TestMethod]
	[DynamicData(
		nameof(ResultWithMappedAncillariesNotCoveringExpectedAncillariesCases.GetTestCases),
		typeof(ResultWithMappedAncillariesNotCoveringExpectedAncillariesCases),
		DynamicDataSourceType.Method,
		DynamicDataDisplayName = nameof(ResultWithMappedAncillariesNotCoveringExpectedAncillariesCases.GetDisplayName),
		DynamicDataDisplayNameDeclaringType = typeof(ResultWithMappedAncillariesNotCoveringExpectedAncillariesCases))]
	public void ReturnsResultWithMappedAncillariesNotCoveringExpectedAncillaries(
		string caseName,
		string responseResourceName,
		string routeSignature,
		string offerId,
		Dictionary<string, string> baggageAllowanceAirAncillaryProductKeyMap,
		IReadOnlyList<Ancillary> ancillariesToCover)
	{
		routeSignatureInRaw = routeSignature;
		responseResourceNameInRaw = responseResourceName;
		baggageAllowanceAirAncillaryProductKeyMapInRaw = baggageAllowanceAirAncillaryProductKeyMap;

		var result = CallConvert();

		var offer = result
			.Single(x => x.OfferIdentifier.OfferId == offerId);

		offer
			.MappedAncillaries
			.Covers(ancillariesToCover)
			.Should()
			.BeFalse();
	}

	private IReadOnlyList<OfferForOptimization<ExternalPricingReference>> CallConvert()
	{
		var sut = Create();

		return sut
			.Convert(
				rawBuilder.Invoke()
			);
	}

	private AllOffersForOptimizationFlowResponseConverter Create()
	{
		return new AllOffersForOptimizationFlowResponseConverter(
			new CabinTypeResolver(),
			exchangeRateProviderMock.Object,
			new AlternativeAncillaryProductKeysListResolver()
		);
	}
}