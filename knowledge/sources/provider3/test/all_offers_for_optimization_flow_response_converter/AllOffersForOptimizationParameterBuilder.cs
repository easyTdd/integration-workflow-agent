using Copilot.CommonDataHolders;
using Copilot.Sources.Provider3.Parameters;
using Copilot.Test.Builders.Source.Optimization.Models;
using System;
using System.Collections.Generic;

namespace Copilot.Test.Builders.Sources.Provider3.Parameters;

[EasyTdd.Generators.BuilderFor(typeof(AllOffersForOptimizationParameter))]
public partial class AllOffersForOptimizationParameterBuilder
{
	public static AllOffersForOptimizationParameterBuilder Default()
	{
		return new AllOffersForOptimizationParameterBuilder(
			() => default,
			() => default,
			() => default
		);
	}
}