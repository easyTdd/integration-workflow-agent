using Copilot.CommonDataHolders.Results.TransportEvent.Air;
using Copilot.CommonDataHolders.SecondaryProducts;
using Copilot.Source.Optimization.Models;
using Copilot.Test.Builders.CommonDataHolders.Results.TransportEvent.Air;
using Copilot.Test.Builders.Source.Optimization.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Copilot.Sources.Provider3.UnitTest.Services.Optimization.TestCases.AllOffersForOptimizationResponseFlowConverterIntegratedTests;

public class ResultWithMappedAncillariesCoveringExpectedAncillariesCases
{
    const string OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance = "3I3LOZ_R0N3KHTA6QN3DPGPTSRDQA4LNP26";
    const string OfferIdWithCarryOnRoundTripBaggageAllowance = "4I3LOZ_R0N3KHTA6QN3DPGPTSRDQA4LNP26";
    const string OfferIdWithCarryOnAndCheckedOutboundBaggageAllowance = "5I3LOZ_R0N3KHTA6QN3DPGPTSRDQA4LNP26";

    static readonly FlightInfo[] outboundFlightInfos =
    [
        FlightInfoBuilder
        .Default()
        .WithOrigin("SVG")
        .WithDestination("WAW")
        .WithMarketingCarrier("P3")
        .WithOperatingCarrier("P3")
        .WithFlightNumber("490")
        .WithAircraftEquipment("7M8")
        .WithDeparture(DateTime.Parse("2026-07-21T11:25:00"))
        .WithGroup(1)
        .Build(),
    FlightInfoBuilder
        .Default()
        .WithOrigin("WAW")
        .WithDestination("LHR")
        .WithMarketingCarrier("P3")
        .WithOperatingCarrier("P3")
        .WithFlightNumber("279")
        .WithAircraftEquipment("7M8")
        .WithDeparture(DateTime.Parse("2026-07-21T15:20:00"))
        .WithGroup(1)
        .Build()
    ];

    static readonly FlightInfo[] inboundFlightInfos =
    [
        FlightInfoBuilder
        .Default()
        .WithOrigin("LHR")
        .WithDestination("WAW")
        .WithMarketingCarrier("P3")
        .WithOperatingCarrier("P3")
        .WithFlightNumber("280")
        .WithAircraftEquipment("7M8")
        .WithDeparture(DateTime.Parse("2026-07-30T18:10:00"))
        .WithGroup(2)
        .Build(),
    FlightInfoBuilder
        .Default()
        .WithOrigin("WAW")
        .WithDestination("SVG")
        .WithMarketingCarrier("P3")
        .WithOperatingCarrier("P3")
        .WithFlightNumber("489")
        .WithAircraftEquipment("7M8")
        .WithDeparture(DateTime.Parse("2026-07-31T08:15:00"))
        .WithGroup(2)
        .Build()
    ];

    public static IEnumerable<object[]> GetTestCases()
	{
		yield return CreateTestCase(
			"When baggageAllowance mapping has CarryOn bag map to 800, roundtrip 800 secondary product is covered by offer with CarryOn and Checked round trip baggage allowance.",
			"AirShopping.AllOffers.RoundTrip",
			"SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
			OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance,
			new Dictionary<string, string>
			{
				["CarryOn"] = "BAG/XX//800"
			},
			[
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(800)
					)
					.WithFlightInfos(
						outboundFlightInfos
							.Concat(inboundFlightInfos)
							.ToArray()
					)
					.Build()
			]
		);

		yield return CreateTestCase(
			"When baggageAllowance mapping has CarryOn bag map to 800, roundtrip 800 secondary product is covered by offer with CarryOn round trip baggage allowance.",
			"AirShopping.AllOffers.RoundTrip",
			"SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
			OfferIdWithCarryOnRoundTripBaggageAllowance,
			new Dictionary<string, string>
			{
				["CarryOn"] = "BAG/XX//800"
			},
			[
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(800)
					)
					.WithFlightInfos(
						outboundFlightInfos
							.Concat(inboundFlightInfos)
							.ToArray()
					)
					.Build()
			]
		);

		yield return CreateTestCase(
			"When baggageAllowance mapping has Checked bag map to 800 and CarryOn bag map to 900, outbound 800 and 900 secondary products are covered by offer with CarryOn and Checked round trip baggage allowance.",
			"AirShopping.AllOffers.RoundTrip",
			"SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
			OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance,
			new Dictionary<string, string>
			{
				["Checked"] = "BAG/XX//800",
				["CarryOn"] = "BAG/XX//900"
			},
			[
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(800)
					)
					.WithFlightInfos(
						outboundFlightInfos
					)
					.Build(),
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(900)
					)
					.WithFlightInfos(
						outboundFlightInfos
					)
					.Build()
			]
		);

		yield return CreateTestCase(
			"When baggageAllowance mapping has Checked bag map to 800 and CarryOn bag map to 900, outbound 900 secondary product is covered by offer with CarryOn round trip baggage allowance.",
			"AirShopping.AllOffers.RoundTrip",
			"SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
			OfferIdWithCarryOnRoundTripBaggageAllowance,
			new Dictionary<string, string>
			{
				["Checked"] = "BAG/XX//800",
				["CarryOn"] = "BAG/XX//900"
			},
			[
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(900)
					)
					.WithFlightInfos(
						outboundFlightInfos
					)
					.Build()
			]
		);

		yield return CreateTestCase(
			"When baggageAllowance mapping has Checked bag map to 800 and CarryOn bag map to 900, outbound 800 and 900 secondary products are covered by offer with CarryOn and Checked outbound baggage allowance.",
			"AirShopping.AllOffers.RoundTrip",
			"SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
			OfferIdWithCarryOnAndCheckedOutboundBaggageAllowance,
			new Dictionary<string, string>
			{
				["Checked"] = "BAG/XX//800",
				["CarryOn"] = "BAG/XX//900"
			},
			[
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(800)
					)
					.WithFlightInfos(
						outboundFlightInfos
					)
					.Build(),
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(900)
					)
					.WithFlightInfos(
						outboundFlightInfos
					)
					.Build()
			]
		);

		yield return CreateTestCase(
			"When baggageAllowance mapping has Checked bag map to 800 and CarryOn bag map to 900, inbound 800 and 900 secondary products are covered by offer with CarryOn and Checked round trip baggage allowance.",
			"AirShopping.AllOffers.RoundTrip",
			"SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
			OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance,
			new Dictionary<string, string>
			{
				["Checked"] = "BAG/XX//800",
				["CarryOn"] = "BAG/XX//900"
			},
			[
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(800)
					)
					.WithFlightInfos(
						inboundFlightInfos
					)
					.Build(),
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(900)
					)
					.WithFlightInfos(
						inboundFlightInfos
					)
					.Build()
			]
		);

		yield return CreateTestCase(
			"When baggageAllowance mapping has Checked bag map to 800 and CarryOn bag map to 900, inbound 900 secondary product is covered by offer with CarryOn round trip baggage allowance.",
			"AirShopping.AllOffers.RoundTrip",
			"SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
			OfferIdWithCarryOnRoundTripBaggageAllowance,
			new Dictionary<string, string>
			{
				["Checked"] = "BAG/XX//800",
				["CarryOn"] = "BAG/XX//900"
			},
			[
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(900)
					)
					.WithFlightInfos(
						inboundFlightInfos
					)
					.Build()
			]
		);

		yield return CreateTestCase(
			"When baggageAllowance mapping has Checked bag map to 800, roundtrip 800 secondary product is covered by offer with CarryOn and Checked round trip baggage allowance.",
			"AirShopping.AllOffers.RoundTrip",
			"SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
			OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance,
			new Dictionary<string, string>
			{
				["Checked"] = "BAG/XX//800"
			},
			[
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(800)
					)
					.WithFlightInfos(
						outboundFlightInfos
						.Concat(inboundFlightInfos)
						.ToArray()
					)
					.Build()
			]
		);

		yield return CreateTestCase(
			"When baggageAllowance mapping has Checked bag map to 800 and CarryOn bag map to 900, roundtrip 800 and 900 secondary products are covered by offer with CarryOn and Checked round trip baggage allowance.",
			"AirShopping.AllOffers.RoundTrip",
			"SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
			OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance,
			new Dictionary<string, string>
			{
				["Checked"] = "BAG/XX//800",
				["CarryOn"] = "BAG/XX//900"
			},
			[
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(800)
					)
					.WithFlightInfos(
						outboundFlightInfos
						.Concat(inboundFlightInfos)
						.ToArray()
					)
					.Build(),
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(900)
					)
					.WithFlightInfos(
						outboundFlightInfos
						.Concat(inboundFlightInfos)
						.ToArray()
					)
					.Build()
			]
		);

		yield return CreateTestCase(
			"When baggageAllowance mapping has Checked bag map to 800 and 801 and CarryOn bag map to 900, roundtrip 800, 801 and 900 secondary products are covered by offer with CarryOn and Checked round trip baggage allowance.",
			"AirShopping.AllOffers.RoundTrip",
			"SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
			OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance,
			new Dictionary<string, string>
			{
				["Checked"] = "BAG/XX//800;BAG/XX//801",
				["CarryOn"] = "BAG/XX//900"
			},
			[
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(800)
					)
					.WithFlightInfos(
						outboundFlightInfos
						.Concat(inboundFlightInfos)
						.ToArray()
					)
					.Build(),
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(801)
					)
					.WithFlightInfos(
						outboundFlightInfos
						.Concat(inboundFlightInfos)
						.ToArray()
					)
					.Build(),
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(900)
					)
					.WithFlightInfos(
						outboundFlightInfos
						.Concat(inboundFlightInfos)
						.ToArray()
					)
					.Build()
			]
		);

		yield return CreateTestCase(
			"When baggageAllowance mapping has Checked bag map to 800 and 900 and CarryOn bag map to 900, roundtrip 800 and 900 secondary products are covered by offer with CarryOn and Checked round trip baggage allowance.",
			"AirShopping.AllOffers.RoundTrip",
			"SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
			OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance,
			new Dictionary<string, string>
			{
				["Checked"] = "BAG/XX//800;BAG/XX//900",
				["CarryOn"] = "BAG/XX//900"
			},
			[
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(800)
					)
					.WithFlightInfos(
						outboundFlightInfos
						.Concat(inboundFlightInfos)
						.ToArray()
					)
					.Build(),
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(900)
					)
					.WithFlightInfos(
						outboundFlightInfos
						.Concat(inboundFlightInfos)
						.ToArray()
					)
					.Build()
			]
		);

		yield return CreateTestCase(
			"When baggageAllowance mapping has Checked alternatives 800 or 801 and CarryOn bag map to 900, roundtrip 800 and 900 secondary products are covered by offer with CarryOn and Checked round trip baggage allowance.",
			"AirShopping.AllOffers.RoundTrip",
			"SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
			OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance,
			new Dictionary<string, string>
			{
				["Checked"] = "BAG/XX//800|BAG/XX//801",
				["CarryOn"] = "BAG/XX//900"
			},
			[
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(800)
					)
					.WithFlightInfos(
						outboundFlightInfos
						.Concat(inboundFlightInfos)
						.ToArray()
					)
					.Build(),
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(900)
					)
					.WithFlightInfos(
						outboundFlightInfos
						.Concat(inboundFlightInfos)
						.ToArray()
					)
					.Build()
			]
		);

		yield return CreateTestCase(
			"When baggageAllowance mapping has Checked alternatives 800 or 801 and CarryOn bag map to 900, roundtrip 801 and 900 secondary products are covered by offer with CarryOn and Checked round trip baggage allowance.",
			"AirShopping.AllOffers.RoundTrip",
			"SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
			OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance,
			new Dictionary<string, string>
			{
				["Checked"] = "BAG/XX//800|BAG/XX//801",
				["CarryOn"] = "BAG/XX//900"
			},
			[
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(801)
					)
					.WithFlightInfos(
						outboundFlightInfos
						.Concat(inboundFlightInfos)
						.ToArray()
					)
					.Build(),
				AncillaryBuilder
					.Default()
					.WithAncillaryProductKey(
						new SecondaryProductAirAncillaryProductKey(900)
					)
					.WithFlightInfos(
						outboundFlightInfos
						.Concat(inboundFlightInfos)
						.ToArray()
					)
					.Build()
			]
		);
	}

	private static object[] CreateTestCase(
		string caseName,
		string responseResourceName,
		string routeSignature,
		string offerId,
		Dictionary<string, string> baggageAllowanceAirAncillaryProductKeyMap,
		IReadOnlyList<Ancillary> ancillariesToCover)
	{
		return
		[
			caseName,
			responseResourceName,
			routeSignature,
			offerId,
			baggageAllowanceAirAncillaryProductKeyMap,
			ancillariesToCover
		];
	}

	public static string GetDisplayName(MethodInfo methodInfo, object[] values)
	{
		return values[0].ToString();
	}
}