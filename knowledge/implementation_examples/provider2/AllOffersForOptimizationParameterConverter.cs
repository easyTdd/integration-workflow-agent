using Copilot.CommonDataHolders;
using Copilot.Source.Optimization.Models;
using Copilot.Source.Services;
using Copilot.Sources.Provider2.Parameters;
using System;

namespace Copilot.Sources.Provider2.Services.Optimization;

public class AllOffersForOptimizationParameterConverter(IGuidProvider guidProvider) 
	: IDomainConverter<
		AllOffersForOptimizationRaw<SourceCredential, SourceConfiguration>,
		AllOffersForOptimizationParameter>
{
	public AllOffersForOptimizationParameter Convert(
		AllOffersForOptimizationRaw<SourceCredential, SourceConfiguration> raw)
	{
		if (raw == null)
		{
			throw new ArgumentNullException(nameof(raw));
		}

		return new AllOffersForOptimizationParameter(
			new TransactionDetails(guidProvider.Get()),
			raw.SearchCriteria,
			raw.SourceConfiguration.BaggageAllowanceAirAncillaryProductKeyMap,
			raw.SourceConfiguration.YouthSearchAccountCode
		);
	}
}