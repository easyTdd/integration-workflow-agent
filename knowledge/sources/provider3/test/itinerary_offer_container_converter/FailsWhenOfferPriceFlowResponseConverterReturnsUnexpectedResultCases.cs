using Copilot.CommonDataHolders.Results.TransportEvent;
using Copilot.Test.Builders.CommonDataHoldersLib.Results.TransportEvent;
using Copilot.Test.Builders.CommonDataHolders.Results.TransportEvent;
using System.Collections.Generic;
using System.Reflection;

namespace Copilot.Sources.Provider3.UnitTest.Services.Optimization.TestCases.ItineraryOfferContainerConverterTests;

public class FailsWhenOfferPriceFlowResponseConverterReturnsUnexpectedResultCases
{
	public static IEnumerable<object[]> GetTestCases()
	{
		yield return CreateTestCase(
			"null",
			null
		);

		yield return CreateTestCase(
			"empty", //Set value for caseName
			new ItineraryOffersContainerSet(
				CommonDataHolders.Source.Provider3,
				[]
			)
		);

		yield return CreateTestCase(
			"more than one container", //Set value for caseName
			new ItineraryOffersContainerSet(
				CommonDataHolders.Source.Provider3,
				[
					ItineraryOffersContainerBuilder.Default(),
					ItineraryOffersContainerBuilder.Default()
				]
			)
		);

		yield return CreateTestCase(
			"more than one offer in a container", //Set value for caseName
			new ItineraryOffersContainerSet(
				CommonDataHolders.Source.Provider3,
				[
					ItineraryOffersContainerBuilder
						.Default()
						.WithOffers(
							OfferBuilder.Default(),
							OfferBuilder.Default()
						)
				]
			)
		);
	}

	private static object[] CreateTestCase(
		string caseName,
		ItineraryOffersContainerSet offerPriceFlowResponseConverterResult)
	{
		return
		[
			caseName,
			offerPriceFlowResponseConverterResult
		];
	}

	public static string GetDisplayName(MethodInfo methodInfo, object[] values)
	{
		return values[0].ToString();
	}
}