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

public class ResultWithMappedAncillariesNotCoveringExpectedAncillariesCases
{
    const string OfferIdWithoutBaggageAllowance = "1I3LOZ_R0N3KHTA6QN3DPGPTSRDQA4LNP26";
    const string OfferIdWithoutBaggageAllowanceNoBaggageAssociations = "2I3LOZ_R0N3KHTA6QN3DPGPTSRDQA4LNP26";
    const string OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance = "3I3LOZ_R0N3KHTA6QN3DPGPTSRDQA4LNP26";
    const string OfferIdWithCarryOnRoundTripBaggageAllowance = "4I3LOZ_R0N3KHTA6QN3DPGPTSRDQA4LNP26";
    const string OfferIdWithCarryOnAndCheckedOutboundBaggageAllowance = "5I3LOZ_R0N3KHTA6QN3DPGPTSRDQA4LNP26";
    const string OfferIdWithBaggageAllowanceNotForAllPassengers = "6I3LOZ_R0N3KHTA6QN3DPGPTSRDQA4LNP26";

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

    static readonly FlightInfo[] nonRelatedFlightInfos =
    [
        FlightInfoBuilder
            .Default()
            .WithOrigin("JFK")
            .WithDestination("DXB")
            .WithMarketingCarrier("EK")
            .WithOperatingCarrier("EK")
            .WithFlightNumber("201")
            .WithAircraftEquipment("388")
            .WithDeparture(DateTime.Parse("2025-12-25T22:30:00"))
            .WithGroup(2)
            .Build()
    ];

    public static IEnumerable<object[]> GetTestCases()
    {

        yield return CreateTestCase(
            "When baggageAllowance mapping is empty, outbound 800 secondary product is not covered by offer with CarryOn and Checked round trip baggage allowance.",
            "AirShopping.AllOffers.RoundTrip",
            "SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
            OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance,
            new Dictionary<string, string>(),
            [
                AncillaryBuilder
                    .Default()
                    .WithAncillaryProductKey(
                        new SecondaryProductAirAncillaryProductKey(800)
                    )
                    .WithFlightInfos(
                        outboundFlightInfos
                    )
                    .Build()
            ]
        );

        yield return CreateTestCase(
            "When baggageAllowance mapping has CarryOn bag map to 801, outbound 800 secondary product is not covered by offer with CarryOn and Checked round trip baggage allowance.",
            "AirShopping.AllOffers.RoundTrip",
            "SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
            OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance,
            new Dictionary<string, string>
            {
                ["CarryOn"] = "BAG/XX//801"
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
                    .Build()
            ]
        );

        yield return CreateTestCase(
            "When baggageAllowance mapping has CarryOn bag map to 801|802|803, outbound 801 and outbound 802 secondary products are not covered by offer with CarryOn and Checked round trip baggage allowance.",
            "AirShopping.AllOffers.RoundTrip",
            "SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
            OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance,
            new Dictionary<string, string>
            {
                ["CarryOn"] = "BAG/XX//801|BAG/XX//802|BAG/XX//803"
            },
            [
                AncillaryBuilder
                    .Default()
                    .WithAncillaryProductKey(
                        new SecondaryProductAirAncillaryProductKey(801)
                    )
                    .WithFlightInfos(
                        outboundFlightInfos
                    )
                    .Build(),
                AncillaryBuilder
                    .Default()
                    .WithAncillaryProductKey(
                        new SecondaryProductAirAncillaryProductKey(802)
                    )
                    .WithFlightInfos(
                        outboundFlightInfos
                    )
                    .Build()
            ]
        );

        yield return CreateTestCase(
            "When baggageAllowance mapping has CarryOn bag map to 801, outbound and inbound 801 secondary product are not covered by offer with CarryOn and Checked baggage allowance that is not for all passengers.",
            "AirShopping.AllOffers.RoundTrip",
            "SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
            OfferIdWithBaggageAllowanceNotForAllPassengers,
            new Dictionary<string, string>
            {
                ["Checked"] = "BAG/XX//801"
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
                    .Build()
            ]
        );

        yield return CreateTestCase(
            "When baggageAllowance mapping has CarryOn bag map to 801, ancillary spanning outbound, inbound and unrelated segment is not covered by offer with CarryOn baggage allowance.",
            "AirShopping.AllOffers.RoundTrip",
            "SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
            OfferIdWithCarryOnAndCheckedRoundTripBaggageAllowance,
            new Dictionary<string, string>
            {
                ["CarryOn"] = "BAG/XX//801"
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
                            .Concat(nonRelatedFlightInfos)
                            .ToArray()
                    )
                    .Build()
            ]
        );

        yield return CreateTestCase(
            "When baggageAllowance mapping has CarryOn bag map to 801, roundtrip 801 secondary product is not covered by offer with CarryOn and Checked outbound baggage allowance.",
            "AirShopping.AllOffers.RoundTrip",
            "SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
            OfferIdWithCarryOnAndCheckedOutboundBaggageAllowance,
            new Dictionary<string, string>
            {
                ["CarryOn"] = "BAG/XX//801"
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
                    .Build()
            ]
        );

        yield return CreateTestCase(
            "When baggageAllowance mapping has CarryOn bag map to 801 but offer baggage allowance quantity is 0, outbound and inbound 801 secondary product are not covered by the offer.",
            "AirShopping.AllOffers.RoundTrip",
            "SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
            OfferIdWithoutBaggageAllowance,
            new Dictionary<string, string>
            {
                ["CarryOn"] = "BAG/XX//801"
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
                    .Build()
            ]
        );



        yield return CreateTestCase(
            "When baggageAllowance mapping has CarryOn bag map to 801 but offer has no baggage associations, outbound and inbound 801 secondary product are not covered by the offer.",
            "AirShopping.AllOffers.RoundTrip",
            "SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
            OfferIdWithoutBaggageAllowanceNoBaggageAssociations,
            new Dictionary<string, string>
            {
                ["CarryOn"] = "BAG/XX//801"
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
                    .Build()
            ]
        );

        yield return CreateTestCase(
            "When baggageAllowance mapping has CarryOn bag map to 800 and Checked bag map to 801, outbound and inbound 801 (checked) secondary product are not covered by offer with CarryOn round trip baggage allowance.",
            "AirShopping.AllOffers.RoundTrip",
            "SVG|WAW|P3|490/WAW|LHR|P3|279/LHR|WAW|P3|280/WAW|SVG|P3|489",
            OfferIdWithCarryOnRoundTripBaggageAllowance,
            new Dictionary<string, string>
            {
                ["CarryOn"] = "BAG/XX//800",
                ["Checked"] = "BAG/XX//801"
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