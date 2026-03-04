using Copilot.CommonDataHolders;
using Copilot.Sources.Provider3.Parameters;
using System;
using System.Linq;

namespace Copilot.Test.Builders.Sources.Provider3.Parameters
{
	[EasyTdd.Generators.BuilderFor(typeof(OfferDetailsForOptimizationParameter))]
	public partial class OfferDetailsForOptimizationParameterBuilder
	{
		public static OfferDetailsForOptimizationParameterBuilder Default()
		{
			return new OfferDetailsForOptimizationParameterBuilder(
				() => default  // Set default transactionDetails value
			);
		}
	}
}