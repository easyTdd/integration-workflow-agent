using Copilot.Sources.Ndc.Contracts.v24._1.Models.AirShoppingResponse;
using Copilot.Sources.Ndc.Contracts.v24._1.Models.OfferPriceResponse;
using System;
using System.Reflection;
using System.Xml.Serialization;

namespace Copilot.Sources.Provider3.UnitTest.Services.Optimization.TestCases;

public static class TestCaseHelper
{
	public static IATA_AirShoppingRS DeserializeAirShoppingResponse(string resourceName)
	{
		var assembly = Assembly.GetExecutingAssembly();

		using (var stream = assembly.GetManifestResourceStream($"Copilot.Sources.Provider3.UnitTest.Services.Optimization.TestCases.{resourceName}.xml"))
		{
			if (stream == null)
			{
				throw new ArgumentException($"Resource '{resourceName}' not found in the assembly.");
			}

			var serializer = new XmlSerializer(typeof(IATA_AirShoppingRS));

			return (IATA_AirShoppingRS)serializer.Deserialize(stream);
		}
	}

	public static IATA_OfferPriceRS DeserializeOfferPriceResponse(string resourceName)
	{
		var assembly = Assembly.GetExecutingAssembly();

		using (var stream = assembly.GetManifestResourceStream($"Copilot.Sources.Provider3.UnitTest.Services.Optimization.TestCases.{resourceName}.xml"))
		{
			if (stream == null)
			{
				throw new ArgumentException($"Resource '{resourceName}' not found in the assembly.");
			}

			var serializer = new XmlSerializer(typeof(IATA_OfferPriceRS));

			return (IATA_OfferPriceRS)serializer.Deserialize(stream);
		}
	}
}