using FluentAssertions;
using Copilot.CommonDataHolders;
using Copilot.Source.Optimization.Models;
using Copilot.Sources.Ndc.Contracts.v24._1.Models.AirShoppingRequest;
using Copilot.Sources.Provider3.Services.Common;
using Copilot.Sources.Provider3.Services.Optimization;
using Copilot.Test.Builders.Source.Optimization.Models;
using Copilot.Test.Builders.Sources.Provider3.Parameters;
using Copilot.Sources.Provider3.UnitTest.Services.Optimization.TestCases.AirShoppingRequestConverterTests;

namespace Copilot.Sources.Provider3.UnitTest.Services.Optimization;

[UsesVerify]
[TestClass]
public partial class AirShoppingRequestConverterTests
{
	static readonly string searchIdInParameter = "e2a1c7b2-4f3a-4b6e-9c2d-8a7e2b1c3f4d";
	private SearchCriteria searchCriteriaInParameter = SearchCriteriaBuilder.Default();

	private AllOffersForOptimizationParameterBuilder parameter;

	[TestInitialize]
	public void TestInitialize()
	{
		parameter = AllOffersForOptimizationParameterBuilder
			.Default()
			.WithTransactionDetails(
				new TransactionDetails(Guid.Parse(searchIdInParameter))
			)
			.WithSearchCriteria(
				() => searchCriteriaInParameter
			);
	}

	[TestMethod]
	public void ConvertThrowsArgumentExceptionWhenParameterIsNotValid()
	{
		parameter = null;

		Action act = () => CallConvert();

		act
			.Should()
			.Throw<ArgumentException>();
	}

	[TestMethod]
	public void SetsCorrelationId()
	{
		var result = CallConvert();

		result
			.Should()
			.NotBeNull();

		result
			.PayloadAttributes
			.CorrelationId
			.Should()
			.Be(searchIdInParameter);
	}

	[TestMethod]
	[DynamicData(
		nameof(SetsFlightRequestCases.GetTestCases),
		typeof(SetsFlightRequestCases),
		DynamicDataSourceType.Method,
		DynamicDataDisplayName = nameof(SetsFlightRequestCases.GetDisplayName),
		DynamicDataDisplayNameDeclaringType = typeof(SetsFlightRequestCases))]
	public async Task SetsFlightRequest(
		string caseName,
		SearchCriteria searchCriteria)
	{
		searchCriteriaInParameter = searchCriteria;

		var result = CallConvert();

		await Verifier
            .Verify(result.Request.FlightRequest)
			.UseParameters(caseName)
			.IgnoreMembersWithType<bool>()
			.DontScrubDateTimes();
	}

	[TestMethod]
	[DynamicData(
		nameof(SetsPaxListCases.GetTestCases),
		typeof(SetsPaxListCases),
		DynamicDataSourceType.Method,
		DynamicDataDisplayName = nameof(SetsPaxListCases.GetDisplayName),
		DynamicDataDisplayNameDeclaringType = typeof(SetsPaxListCases))]
	public async Task SetsPaxList(
		string caseName,
		SearchCriteria searchCriteria)
	{
		searchCriteriaInParameter = searchCriteria;

		var result = CallConvert();

		await Verifier
			.Verify(result.Request.PaxList)
			.UseParameters(caseName)
			.IgnoreMembersWithType<bool>();
	}

	private IATA_AirShoppingRQ CallConvert()
	{
		var sut = Create();

		return sut
			.Convert(
				parameter?.Build()
			);
	}

	private AirShoppingRequestConverter Create()
	{
		return new AirShoppingRequestConverter(
		);
	}
}