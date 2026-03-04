using Copilot.Source.Optimization.Models;
using Copilot.Test.Builders.Source.Optimization.Models;
using System.Reflection;

namespace Copilot.Sources.Provider3.UnitTest.Services.Optimization.TestCases.AirShoppingRequestConverterTests;

public class SetsPaxListCases
{
	public static IEnumerable<object[]> GetTestCases()
	{
		yield return CreateTestCase(
			"Three adults", 
			SearchCriteriaBuilder
				.Default()
				.WithPersonCombination(
					StandardPersonCombinationBuilder
						.Default()
						.WithPassengerAges(38, 21, 12)
						.Build
				)
		);

		yield return CreateTestCase(
			"Full family",
			SearchCriteriaBuilder
				.Default()
				.WithPersonCombination(
					StandardPersonCombinationBuilder
						.Default()
						.WithPassengerAges(38, 21, 10, 1)
						.Build
				)
		);

		yield return CreateTestCase(
			"Child only",
			SearchCriteriaBuilder
				.Default()
				.WithPersonCombination(
					StandardPersonCombinationBuilder
						.Default()
						.WithPassengerAges(11, 7, 3)
						.Build
				)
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