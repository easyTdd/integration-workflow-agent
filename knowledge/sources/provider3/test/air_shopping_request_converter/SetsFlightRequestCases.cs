using Copilot.CommonDataHolders.Results.TransportEvent;
using Copilot.Source.Optimization.Models;
using Copilot.Test.Builders.Source.Optimization.Models;
using System.Reflection;

namespace Copilot.Sources.Provider3.UnitTest.Services.Optimization.TestCases.AirShoppingRequestConverterTests;

public class SetsFlightRequestCases
{
	public static IEnumerable<object[]> GetTestCases()
	{
		var defaultOneWaySearchCriteriaBuilder = SearchCriteriaBuilder
			.DefaultOneWay()
			.WithOrigin("STO")
			.WithDestination("LON")
			.WithDepartureDate(DateTime.Parse("2025-05-15"));

		var defaultRoundTripSearchCriteriaBuilder = SearchCriteriaBuilder
			.Default()
			.WithOrigin("STO")
			.WithDestination("LON")
			.WithDepartureDate(DateTime.Parse("2025-05-15"))
			.WithReturnOrigin("STR")
			.WithReturnDestination("ARN")
			.WithReturnDate(DateTime.Parse("2025-05-25"));

		yield return CreateTestCase(
			"Economy one way",
			defaultOneWaySearchCriteriaBuilder
				.WithCabinType(CabinType.Economy)
		);

		yield return CreateTestCase(
			"Economy round trip",
			defaultRoundTripSearchCriteriaBuilder
				.WithCabinType(CabinType.Economy)
		);

		yield return CreateTestCase(
			"PremiumEconomy one way",
			defaultOneWaySearchCriteriaBuilder
				.WithCabinType(CabinType.PremiumEconomy)
		);

		yield return CreateTestCase(
			"PremiumEconomy round trip",
			defaultRoundTripSearchCriteriaBuilder
				.WithCabinType(CabinType.PremiumEconomy)
		);

		yield return CreateTestCase(
			"Business one way",
			defaultOneWaySearchCriteriaBuilder
				.WithCabinType(CabinType.Business)
		);

		yield return CreateTestCase(
			"Business round trip",
			defaultRoundTripSearchCriteriaBuilder
				.WithCabinType(CabinType.Business)
		);

		yield return CreateTestCase(
			"PremiumBusiness one way",
			defaultOneWaySearchCriteriaBuilder
				.WithCabinType(CabinType.PremiumBusiness)
		);

		yield return CreateTestCase(
			"PremiumBusiness round trip",
			defaultRoundTripSearchCriteriaBuilder
				.WithCabinType(CabinType.PremiumBusiness)
		);

		yield return CreateTestCase(
			"First one way",
			defaultOneWaySearchCriteriaBuilder
				.WithCabinType(CabinType.First)
		);

		yield return CreateTestCase(
			"First round trip",
			defaultRoundTripSearchCriteriaBuilder
				.WithCabinType(CabinType.First)
		);

		yield return CreateTestCase(
			"PremiumFirst one way",
			defaultOneWaySearchCriteriaBuilder
				.WithCabinType(CabinType.PremiumFirst)
		);

		yield return CreateTestCase(
			"PremiumFirst round trip",
			defaultRoundTripSearchCriteriaBuilder
				.WithCabinType(CabinType.PremiumFirst)
		);
	}

	private static object[] CreateTestCase(
		string caseName,
		SearchCriteria searchCriteria)
	{
		return
		[
			caseName,
			searchCriteria
		];
	}

	public static string GetDisplayName(MethodInfo methodInfo, object[] values)
	{
		return values[0].ToString();
	}
}
