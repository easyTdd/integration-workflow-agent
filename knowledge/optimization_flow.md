# Conventions

**Solution folder path**  
For each source, the full solution folder path (for example a `solution_folder_path` field) is provided in the "Knowledge about the source" section of the prompt.  
Always use that value as the base when constructing absolute paths.

**Target project**  
Unless explicitly stated otherwise, create and modify files only in the  
`Copilot.Sources.<SourceName>` project, located under the solution folder path.

**Unit test project**  
The unit test project is `Copilot.Sources.<SourceName>.UnitTest` and is located under the same solution folder path.  
If a namespace contains `UnitTest`, it refers to this unit test project (not a folder inside the source project).

**How to build full paths**  
- **Source project folder**:  
	`<solution_folder_path>\\Copilot.Sources.<SourceName>`
- **Source C# project file**:  
	`<solution_folder_path>\\Copilot.Sources.<SourceName>\\Copilot.Sources.<SourceName>.csproj`
- **Source file inside the source project**:  
	`<solution_folder_path>\\Copilot.Sources.<SourceName>\\<relative_folder_structure>\\<FileName>.cs`
- **Unit test project folder**:  
	`<solution_folder_path>\\Copilot.Sources.<SourceName>.UnitTest`
- **Unit test C# project file**:  
	`<solution_folder_path>\\Copilot.Sources.<SourceName>.UnitTest\\Copilot.Sources.<SourceName>.UnitTest.csproj`
- **Source file inside the unit test project**:  
	`<solution_folder_path>\\Copilot.Sources.<SourceName>.UnitTest\\<relative_folder_structure>\\<FileName>.cs`

**Namespace → folders**  
Map each namespace segment to a nested folder path under `Copilot.Sources.<SourceName>` inside the project folder described above.  
If the namespace contains `UnitTest`, map it under `Copilot.Sources.<SourceName>.UnitTest` instead.

Example:

- **Namespace**  
  `Copilot.Sources.<SourceName>.Services.Optimization`

- **File path**  
  `Copilot.Sources.<SourceName>\Services\Optimization\AllOffersForOptimizationParameterConverter.cs`

Unit test example:

- **Namespace**  
	`Copilot.Sources.<SourceName>.UnitTest.Services.Optimization`

- **File path**  
	`Copilot.Sources.<SourceName>.UnitTest\Services\Optimization\AllOffersForOptimizationParameterConverterTests.cs`

Do **NOT** create folders with dots in their names.

- ❌ `Copilot.Sources.<SourceName>\"SomeNamespace.Inner.Inner"\A.cs`  
- ✅ `Copilot.Sources.<SourceName>\SomeNamespace\Inner\Inner\A.cs`

**Additional guidelines**

- Reuse existing folders; create missing ones as needed.
- Do not move or rename existing files.
- File names must match the main type name (e.g., `OfferDetailsForOptimizationFlow.cs` for `OfferDetailsForOptimizationFlow`).
- One public type per file.
- Do not add or modify files in other projects (e.g., Common, Admin, Tests).
- Do not modify `.csproj` or solution structure unless explicitly instructed.

**Code style requirements**

- Use **file-scoped namespace declarations** for newly created classes.
- **Keep tabs for tabs** – use tab characters for indentation, not spaces.
- Use explicit contract types for response-model conversions. Do not use `dynamic` or untyped collections; use `var` only when the concrete type is obvious from the right-hand side.

---

# Intro

This document is a tutorial for implementing **source-specific shopping cart optimization flows** using the shared ShoppingCartItemsOptimizer infrastructure.

It is split into two phases:

1. **Skeleton** – create minimal, compiling class structures with thin or placeholder implementations.
2. **Implementations** – real logic (not included in this file).

This markdown contains **only the skeleton** part.

---

# Skeleton

This section describes **what classes you must create**, where to put them, and provides **compilable skeletons**.

---

## SourceConfiguration

Extend the `Copilot.Sources.<SourceName>.SourceConfiguration` class so that it implements `Copilot.CommonDataHolders.Configuration.Source.ISourceOptimizationConfiguration`.

> When creating or updating the `SourceConfiguration` class for a source, always add `ISourceOptimizationConfiguration` to the implemented interfaces.

*(No code block here — extend the existing `SourceConfiguration` class in-place.)*

Properties of `ISourceOptimizationConfiguration`:
```csharp
public interface ISourceOptimizationConfiguration
{
	bool BookingOptimizationEnabled { get; }
	IReadOnlyList<string> OptimizableCarriers { get; }
	IReadOnlyDictionary<string, string> BaggageAllowanceAirAncillaryProductKeyMap { get; }
	bool AreChildOnlyBookingsSupported { get; }
}

Extend the `Copilot.Sources.<SourceName>.SourceConfiguration` class so that it also implements `Copilot.CommonDataHolders.Configuration.Source.ISourceYouthOptimizationConfiguration` when the source is a target of youth optimization.

Properties of `ISourceYouthOptimizationConfiguration`:
```csharp
public interface ISourceYouthOptimizationConfiguration
{
	IReadOnlyDictionary<string, Span<int>> YouthOptimizableCarrierAgeRanges { get; }
}
---

## OptimizationCaseGroupResolver

If you use a custom `OptimizationCaseGroup`, add a resolver implementing:

- `IResolver<OptimizationCaseGroupRaw<SourceConfiguration>, TCustomOptimizationCaseGroup>`

At skeleton stage, stub methods with `throw new NotImplementedException();`.

*(No generic code here because the concrete type name is source-specific.)*

---

## AllOffersForOptimizationParameter.cs

**Namespace:** `Copilot.Sources.<SourceName>.Parameters`

```csharp
using System;
using System.Collections.Generic;
using Copilot.CommonDataHolders;
using Copilot.CommonDataHolders.Parameters.Engine.Source;
using Copilot.Source.Optimization.Models;

namespace Copilot.Sources.<SourceName>.Parameters;

[Serializable]
public class AllOffersForOptimizationParameter(
	TransactionDetails transactionDetails,
	SearchCriteria searchCriteria,
	IReadOnlyDictionary<string, string> baggageAllowanceAirAncillaryProductKeyMap)
	: ISourceParameter
{
	public CommonDataHolders.Source Source => CommonDataHolders.Source.<SourceName>;

	public TransactionDetails TransactionDetails { get; } =
		transactionDetails ?? throw new ArgumentNullException(nameof(transactionDetails));

	public SearchCriteria SearchCriteria { get; } =
		searchCriteria ?? throw new ArgumentNullException(nameof(searchCriteria));

	public IReadOnlyDictionary<string, string> BaggageAllowanceAirAncillaryProductKeyMap { get; } =
		baggageAllowanceAirAncillaryProductKeyMap
			?? throw new ArgumentNullException(nameof(baggageAllowanceAirAncillaryProductKeyMap));
}
```

---

## AllOffersForOptimizationFlowResponse.cs

**Namespace:** `Copilot.Sources.<SourceName>.ApiFlows.Responses`

```csharp
namespace Copilot.Sources.<SourceName>.ApiFlows.Responses;

public class AllOffersForOptimizationFlowResponse
{
}
```

---

## AllOffersForOptimizationParameterConverter.cs

**Namespace:** `Copilot.Sources.<SourceName>.Services.Optimization`

```csharp
using System;
using System.Collections.Generic;
using Copilot.CommonDataHolders;
using Copilot.Source.Optimization.Models;
using Copilot.Source.Services;
using Copilot.Sources.<SourceName>.Parameters;

namespace Copilot.Sources.<SourceName>.Services.Optimization;

public class AllOffersForOptimizationParameterConverter
	: IDomainConverter<
		AllOffersForOptimizationRaw<SourceCredential, SourceConfiguration>,
		AllOffersForOptimizationParameter>
{
	public AllOffersForOptimizationParameter Convert(
		AllOffersForOptimizationRaw<SourceCredential, SourceConfiguration> raw)
	{
		return new AllOffersForOptimizationParameter(
			new TransactionDetails(Guid.NewGuid()),
			raw.SearchCriteria,
			raw.SourceConfiguration.BaggageAllowanceAirAncillaryProductKeyMap
		);
	}
}
```

---

## AllOffersForOptimizationFlowResponseConverter.cs

**Namespace:** `Copilot.Sources.<SourceName>.Services.Optimization`

```csharp
using System;
using System.Collections.Generic;
using MrOrange.Framework;
using Copilot.CommonDataHolders;
using Copilot.Source.Optimization.Models;
using Copilot.Source.Services;
using Copilot.Sources.<SourceName>.ApiFlows.Responses;
using Copilot.Sources.<SourceName>.Parameters;
using Copilot.Sources.<SourceName>.Services.Common.Models;

namespace Copilot.Sources.<SourceName>.Services.Optimization;

[ScopedLifecycle]
public class AllOffersForOptimizationFlowResponseConverter
	: IDomainConverter<
		ResultRaw<AllOffersForOptimizationParameter, AllOffersForOptimizationFlowResponse>,
		IReadOnlyList<OfferForOptimization<ExternalPricingReference>>>
{
	public IReadOnlyList<OfferForOptimization<ExternalPricingReference>> Convert(
		ResultRaw<AllOffersForOptimizationParameter, AllOffersForOptimizationFlowResponse> raw)
	{
		return Array.Empty<OfferForOptimization<ExternalPricingReference>>();
	}
}
```

---

## AllOffersForOptimizationFlow.cs

**Namespace:** `Copilot.Sources.<SourceName>.ApiFlows`

```csharp
using System.Threading.Tasks;
using Copilot.Source.ApiClients;
using Copilot.Sources.<SourceName>.ApiFlows.Responses;
using Copilot.Sources.<SourceName>.Parameters;

namespace Copilot.Sources.<SourceName>.ApiFlows;

public class AllOffersForOptimizationFlow
	: IApiFlow<AllOffersForOptimizationParameter, AllOffersForOptimizationFlowResponse>
{
	public Task<AllOffersForOptimizationFlowResponse> CallAsync(
		AllOffersForOptimizationParameter parameter,
		IRestClient restClient)
	{
		return Task.FromResult(new AllOffersForOptimizationFlowResponse());
	}
}
```

---

## AllOffersForOptimizationResolver.cs

**Namespace:** `Copilot.Sources.<SourceName>.Services.Optimization`

```csharp
using System.Collections.Generic;
using Copilot.CommonDataHolders;
using Copilot.Log.EventLogging;
using Copilot.Source.Optimization;
using Copilot.Source.Optimization.Models;
using Copilot.Source.Services;
using Copilot.Sources.<SourceName>.ApiFlows.Responses;
using Copilot.Sources.<SourceName>.Parameters;
using Copilot.Sources.<SourceName>.Services.Common.Models;

namespace Copilot.Sources.<SourceName>.Services.Optimization;

public class AllOffersForOptimizationResolver
	: AllOffersForOptimizationResolverBase<
		SourceCredential,
		SourceConfiguration,
		ExternalPricingReference,
		AllOffersForOptimizationParameter,
		AllOffersForOptimizationFlowResponse>
{
	public AllOffersForOptimizationResolver(
		IDomainConverter<
			AllOffersForOptimizationRaw<SourceCredential, SourceConfiguration>,
			AllOffersForOptimizationParameter> allOffersParameterConverter,
		IBasicSourceApiClientFlow<
			IReadOnlyList<OfferForOptimization<ExternalPricingReference>>,
			AllOffersForOptimizationParameter,
			SourceCredential,
			AllOffersForOptimizationFlowResponse> allOffersForOptimizationBasicFlow,
		IEventLoggerWithContext eventLoggerWithContext)
		: base(
			allOffersParameterConverter,
			allOffersForOptimizationBasicFlow,
			eventLoggerWithContext)
	{
	}
}
```

---

## OfferDetailsForOptimizationParameter.cs

**Namespace:** `Copilot.Sources.<SourceName>.Parameters`

```csharp
using System;
using Copilot.CommonDataHolders;
using Copilot.CommonDataHolders.Parameters.Engine.Source.Search;

namespace Copilot.Sources.<SourceName>.Parameters;

[Serializable]
public class OfferDetailsForOptimizationParameter(TransactionDetails transactionDetails)
	: ISourceSearchParameter
{
	public CommonDataHolders.Source Source => CommonDataHolders.Source.<SourceName>;

	public TransactionDetails TransactionDetails { get; } =
		transactionDetails ?? throw new ArgumentNullException(nameof(transactionDetails));
}
```

---

## OfferDetailsForOptimizationFlowResponse.cs

**Namespace:** `Copilot.Sources.<SourceName>.ApiFlows.Responses`

```csharp
namespace Copilot.Sources.<SourceName>.ApiFlows.Responses;

public class OfferDetailsForOptimizationFlowResponse
{
}
```

---

## OfferDetailsParameterConverter.cs

**Namespace:** `Copilot.Sources.<SourceName>.Services.Optimization`

```csharp
using Copilot.CommonDataHolders;
using Copilot.Source.Optimization.Models;
using Copilot.Sources.<SourceName>.Parameters;
using Copilot.Sources.<SourceName>.Services.Common.Models;

namespace Copilot.Sources.<SourceName>.Services.Optimization;

public class OfferDetailsParameterConverter
	: IDomainConverter<
		OfferDetailsRaw<SourceCredential, SourceConfiguration, ExternalPricingReference>,
		OfferDetailsForOptimizationParameter>
{
	public OfferDetailsForOptimizationParameter Convert(
		OfferDetailsRaw<SourceCredential, SourceConfiguration, ExternalPricingReference> raw)
	{
		return new OfferDetailsForOptimizationParameter(raw.TransactionDetails);
	}
}
```

---

## ItineraryOfferContainerConverter.cs

**Namespace:** `Copilot.Sources.<SourceName>.Services.Optimization`

```csharp
using MrOrange.Framework;
using Copilot.CommonDataHolders;
using Copilot.CommonDataHolders.Results.TransportEvent;
using Copilot.Source.Services;
using Copilot.Sources.<SourceName>.ApiFlows.Responses;
using Copilot.Sources.<SourceName>.Parameters;

namespace Copilot.Sources.<SourceName>.Services.Optimization;

[ScopedLifecycle]
public class ItineraryOfferContainerConverter
	: IDomainConverter<
		ResultRaw<OfferDetailsForOptimizationParameter, OfferDetailsForOptimizationFlowResponse>,
		ItineraryOfferContainer>
{
	public ItineraryOfferContainer Convert(
		ResultRaw<OfferDetailsForOptimizationParameter, OfferDetailsForOptimizationFlowResponse> raw)
	{
		return null!;
	}
}
```

---

## OfferDetailsForOptimizationFlow.cs

**Namespace:** `Copilot.Sources.<SourceName>.ApiFlows`

```csharp
using System.Threading.Tasks;
using Copilot.Source.ApiClients;
using Copilot.Sources.<SourceName>.ApiFlows.Responses;
using Copilot.Sources.<SourceName>.Parameters;

namespace Copilot.Sources.<SourceName>.ApiFlows;

public class OfferDetailsForOptimizationFlow
	: IApiFlow<OfferDetailsForOptimizationParameter, OfferDetailsForOptimizationFlowResponse>
{
	public Task<OfferDetailsForOptimizationFlowResponse> CallAsync(
		OfferDetailsForOptimizationParameter parameter,
		IRestClient restClient)
	{
		return Task.FromResult(new OfferDetailsForOptimizationFlowResponse());
	}
}
```

---

## OfferDetailsResolver.cs

**Namespace:** `Copilot.Sources.<SourceName>.Services.Optimization`

```csharp
using MrOrange.Framework;
using Copilot.CommonDataHolders;
using Copilot.CommonDataHolders.Results.TransportEvent;
using Copilot.Log.EventLogging;
using Copilot.Source.Optimization;
using Copilot.Source.Optimization.Models;
using Copilot.Source.Services;
using Copilot.Sources.<SourceName>.ApiFlows.Responses;
using Copilot.Sources.<SourceName>.Parameters;
using Copilot.Sources.<SourceName>.Services.Common.Models;

namespace Copilot.Sources.<SourceName>.Services.Optimization;

[ScopedLifecycle]
public class OfferDetailsResolver
	: OfferDetailsResolverBase<
		SourceCredential,
		SourceConfiguration,
		ExternalPricingReference,
		OfferDetailsForOptimizationParameter,
		OfferDetailsForOptimizationFlowResponse>
{
	public OfferDetailsResolver(
		IDomainConverter<
			OfferDetailsRaw<SourceCredential, SourceConfiguration, ExternalPricingReference>,
			OfferDetailsForOptimizationParameter> offerDetailsParameterConverter,
		IBasicSourceApiClientFlow<
			ItineraryOfferContainer,
			OfferDetailsForOptimizationParameter,
			SourceCredential,
			OfferDetailsForOptimizationFlowResponse> offerDetailsFlow,
		IEventLoggerWithContext eventLoggerWithContext)
		: base(
			offerDetailsParameterConverter,
			offerDetailsFlow,
			eventLoggerWithContext)
	{
	}
}
```

---

## ShoppingCartItemsOptimizer.cs

**Namespace:** `Copilot.Sources.<SourceName>.Services.Optimization`

```csharp
using System.Collections.Generic;
using Copilot.CommonDataHolders;
using Copilot.CommonDataHolders.Models;
using Copilot.CommonDataHolders.Results.TransportEvent;
using Copilot.Source.Optimization;
using Copilot.Source.Optimization.Models;
using Copilot.Source.SourceConfigurationFactories;
using Copilot.Source.SourceCredentialFactories;
using Copilot.Sources.<SourceName>.Services.Common.Models;

namespace Copilot.Sources.<SourceName>.Services.Optimization;

public class ShoppingCartItemsOptimizer
	: ShoppingCartItemsOptimizerBase<
		SourceCredential,
		SourceConfiguration,
		ExternalPricingReference>
{
	public ShoppingCartItemsOptimizer(
		ISourceCredentialFactory<SourceCredential> sourceCredentialFactory,
		ISourceConfigurationFactory<SourceConfiguration> sourceConfigurationFactory,
		IOptimizeActionFactory optimizeActionFactory,
		IOptimizationCasesResolver<SourceConfiguration> optimizationCasesResolver,
        IOptimizationCaseApplicabilityEvaluator optimizationCaseApplicabilityEvaluator,
		ICaseDataWithAllOfferForOptimizationResolver<
			SourceCredential,
			SourceConfiguration,
			ExternalPricingReference> caseDataWithAllOfferForOptimizationResolver,
		ICaseDataWithOfferDetailResolver<
			SourceCredential,
			SourceConfiguration,
			ExternalPricingReference> caseDataWithOfferDetailResolver,
		IResolver<ItemsToAddRaw, IReadOnlyList<ShoppingCartItemToAdd>> itemsToAddResolver,
		IProvider<ISpecificItemsOptimizationLogger> optimizationLoggerProvider,
		IResolver<ItineraryOfferAdjustedToInitialDeferredPricingRaw, ItineraryOfferContainer>
			itineraryOfferAdjustedToInitialDeferredPricingResolver)
		: base(
			sourceCredentialFactory,
			sourceConfigurationFactory,
			optimizeActionFactory,
			optimizationCasesResolver,
			optimizationCaseApplicabilityEvaluator,
			caseDataWithAllOfferForOptimizationResolver,
			caseDataWithOfferDetailResolver,
			itemsToAddResolver,
			optimizationLoggerProvider,
			itineraryOfferAdjustedToInitialDeferredPricingResolver)
	{
	}
}
```
---

# AllOffersForOptimizationFlowResponseConverter implementation

The `AllOffersForOptimizationFlowResponseConverter` produces a list of
`OfferForOptimization<TExternalPricingReference>`, which are simplified representations
of source offers used during the optimization process.

It must implement:

- `Copilot.CommonDataHolders.IDomainConverter<Copilot.Source.Services.ResultRaw<Copilot.Sources.<SourceName>.Parameters.AllOffersForOptimizationParameter, Copilot.Sources.<Sources>.ApiFlows.Responses.AllOffersForOptimizationFlowResponse>, IReadOnlyList<OfferForOptimization<Copilot.Sources.<SourceName>.Services.Common.Models.ExternalPricingReference>>>`

Core responsibility: map baggage allowance to ancillary coverage.

This converter evaluates the baggage allowance included in each fare offer and
determines whether it satisfies selected ancillary or secondary product baggage
items. This satisfaction is represented as ancillary coverage in the resulting
`OfferForOptimization`.

Key responsibilities (observed across implementations):
- Filter offers by the requested route signature so only relevant offers are
	returned (one-way or round-trip logic may be source-specific).
- Build quick lookup maps from response `DataLists` (journeys, segments,
	price classes, baggage allowances) to drive mapping logic efficiently.
- Resolve flight information and segment groups to accurately associate
	coverage with the correct itinerary legs.
- Evaluate whether a baggage allowance applies to all passengers in the offer
	(PAX matching), and apply additional allowance eligibility rules when needed
	(e.g., quantity > 0 or checked-bag weight thresholds).
- Compute mapped ancillaries per segment or segment group using the resolved
	alternative product key mappings.

To resolve the list of `AlternativeAncillaryProductKeys`, the
`Copilot.CommonDataHolders.IResolver<AlternativeAncillaryProductKeysListRaw, IReadOnlyList<AlternativeAncillaryProductKeys>>`
must be used (directly or indirectly via another resolver). This resolver is
injected via the DI container and its implementation lives in
`Copilot.Source.Optimization.AlternativeAncillaryProductKeysListResolver`.
`AlternativeAncillaryProductKeysListRaw` and `AlternativeAncillaryProductKeys` resides in `Copilot.Source.Optimization.Models` namespace.
To resolve a `Copilot.CommonDataHolders.Results.TransportEvent.CabinType` use the `Copilot.CommonDataHolders.IResolver<CabinTypeRaw, CabinType>`. The `CabinTypeRaw` is places in `Copilot.Sources.<SourceName>.Services.Common.Models` namespace.
Depending on the source, it may accept either a baggage allowance type code +
the mapping dictionary, or the full baggage allowance object + the mapping
dictionary. This resolver encapsulates the logic needed to interpret the
provided baggage allowance-to-ancillary product key mapping.

Example:

- If a fare includes a 25kg baggage allowance, and the traveler selected a
	"PRE PAID 20kg" ancillary, the converter checks
	`BaggageAllowanceAirAncillaryProductKeyMap` (from
	`AllOffersForOptimizationParameter`) to determine whether the allowance covers
	the selected item.
- If a secondary product was selected instead, and the mapping indicates it is
	covered by the allowance, the converter may translate that coverage into an
	equivalent ancillary coverage so the optimization engine can consume it.

Data sources:

- From `AllOffersForOptimizationFlowResponse`: pricing, baggage allowance,
	offer identifiers, brand references, and other response values returned by the
	source.
- From `AllOffersForOptimizationParameter`: selected ancillaries or secondary
	products and the baggage mapping (`BaggageAllowanceAirAncillaryProductKeyMap`).

Output:

The result is a list of `OfferForOptimization<Copilot.Sources.<SourceName>.Services.Common.Models.ExternalPricingReference>`, each
including:

- A unique offer identifier (offer/owner, and sometimes offer item or
	passenger context as required by the source).
- Final total price.
- Covered ancillaries (mapped per segment or segment group where required).
- Cabin types per segment (resolved from price class or fare basis data).
- Any itinerary or fare details needed for downstream price comparisons.

OfferForOptimization structure:

Constructor signature:

```
public OfferForOptimization(
	TExternalPricingReference externalPricingReference,
	Money price,
	IMappedAncillaries mappedAncillaries,
	IReadOnlyList<CabinType> cabinTypesPerSegment,
	Guid searchId)
```

Parameter details:

- `externalPricingReference` (`TExternalPricingReference`): the source-specific offer identifier
	created earlier in the flow. For each source it is located at
	`Copilot.Sources.<SourceName>.Services.Common.Models.ExternalPricingReference`.
- `price`: total price of the offer. This can be sourced directly from the
	Offer element, or from the single OfferItem when there is only one
	OfferItem element in the offer. In NDC responses this may be provided as
	`TotalPrice`, `TotalAmount`, or a similar field depending on the source.
- `mappedAncillaries`: derived by calculating which segments are covered by
	baggage allowance and mapping which ancillaries or secondary products are
	covered by those allowances. Treat baggage allowance as present only when
	(a) it applies to all passengers in the offer, (b) it does not have an
	explicit 0 quantity, and (c) it does not have an explicit 0 weight.
- `cabinTypesPerSegment`: cabin type per direction. In NDC, a trip per
	direction is typically referred to as a journey, pax journey, or similar.
	Resolve each cabin type using
	`Copilot.CommonDataHolders.IResolver<Copilot.Sources.<SourceName>.Services.Common.Models.CabinTypeRaw, CabinType>`
	by reading the raw cabin type data for each journey/segment. The response
	sometimes provides a cabin type name, sometimes a cabin type code, sometimes
	both. Inspect the relevant CabinTypeRaw class and decide which field(s) to map for the
	resolver input.
- `searchId`: correlation identifier used across related requests. See the
	SearchId guidance below.

This enables the optimizer to compare strategies such as:

- Selecting a fare that includes baggage via allowance.
- Selecting a cheaper fare and purchasing baggage separately.

Currency considerations:

Currency override is refused, so returned prices may be in a currency different
from the POS currency requested in `SearchCriteria.CurrencyCode`.

If the returned currency differs from the POS currency, this converter must use
the injected `MrOrange.Framework.Monetary.IExchangeRateProvider` to retrieve a conversion rate and convert
all totals so that the resulting `OfferForOptimization` always uses the POS
currency. Some sources also provide currency metadata (divisors/decimals) that
must be applied when resolving totals before conversion. Implementations may
cache exchange rates for repeated conversions within the same response.

Consider setting `SearchId`:

Some sources require the same correlation ID to be passed across related
requests. The `OfferForOptimization` object includes a `SearchId` property that
can be used for this purpose. This ID can be set either by the
`AllOffersForOptimizationParameterConverter` and passed through the
`AllOffersForOptimizationParameter` to the
`AllOffersForOptimizationFlowResponseConverter`, or it can be generated
explicitly within the `AllOffersForOptimizationFlowResponseConverter` itself.
This ensures consistent correlation when passing offers to the
`OfferDetailsResolver`.

---

## AllOffersForOptimizationFlow implementation

The `AllOffersForOptimizationFlow` is responsible for producing the
`AllOffersForOptimizationFlowResponse` by calling the appropriate source API clients.

It must implement:

- `IApiFlow<Copilot.Sources.<SourceName>.Parameters.AllOffersForOptimizationParameter, Copilot.Sources.<SourceName>.ApiFlows.Responses.AllOffersForOptimizationFlowResponse>`

### Implementation Overview

This service uses the input from `Copilot.Sources.<SourceName>.Parameters.AllOffersForOptimizationParameter` to construct
request objects for source-specific API clients. Typical fields include search criteria,
transaction details, and baggage mapping.

The implementation should:

- Convert input into source-specific request formats.
- Call one or more `Copilot.Source.ApiClients.IApiClient<TRequest,TResponse>` to retrieve all offers (not just the cheapest). The implementation is found in the `Copilot.Sources.<SourceName>.ApiClients` namespace.
- Return a raw response wrapped in `Copilot.Sources.<SourceName>.ApiFlows.Responses.AllOffersForOptimizationFlowResponse`.

Alternative implementation:
- Use `Copilot.Source.ApiClients.IApiClientFlow<TParameter, TRequest, TResponse>`, where `TParameter` is the API flow parameter (in this case `Copilot.Sources.<SourceName>.Parameters.AllOffersForOptimizationParameter`), `TRequest` is the API client request type, and `TResponse` is the API client response type. A generic implementation calls `Copilot.CommonDataHolders.IDomainConverter<TParameter, TRequest>` to convert the parameter into the request object, then calls `Copilot.Source.ApiClients.IApiClient<TRequest, TResponse>`. This helps because the caller of `IApiClientFlow` does not have to handle orchestration.

This response is then used by the response converter to produce optimization-ready
offer objects.

### RequestConverter naming and namespace rules

RequestConverter naming rule:
- If the request type is IATA_AirShoppingRQ / AirShoppingRQ / AirShoppingRequest (or similar), name it AirShoppingRequestConverter.
- If the request type is IATA_ShopRQ (or similar), name it ShopRequestConverter.

Namespace rule:
- The request converter must be saved in the Copilot.Sources.<SourceName>.Services.Optimization namespace.

### RequestConverter scope guidance

In most cases, the RequestConverter should populate only the Request property on the API client request model. Other parts of the request object are typically prefilled by deserializer or infrastructure logic elsewhere in the system, so avoid populating them unless explicitly required by source-specific guidance.

# AllOffersForOptimizationParameterConverter implementation

At this point, all properties for AllOffersForOptimizationParameter are already discovered. The goal of this converter is to fill parameters from `Copilot.Source.Optimization.Models.AllOffersForOptimizationRaw<Copilot.Sources.<SourceName>.SourceCredential, Copilot.Sources.<SourceName>.SourceConfiguration>`. Most properties are straightforwardly taken from `AllOffersForOptimizationRaw`. If something is missing, add a property to the `SourceConfiguration` class and take it from there.

---

# ItineraryOfferContainerConverter implementation

Implement `ItineraryOfferContainerConverter` as a thin adapter that validates
input, delegates mapping to the existing offer-price response converter, and
returns a single `Copilot.CommonDataHolders.Results.TransportEvent.ItineraryOfferContainer`.

It must implement
`Copilot.CommonDataHolders.IDomainConverter<
	Copilot.Source.Services.ResultRaw<Copilot.Sources.<SourceName>.Parameters.OfferDetailsForOptimizationParameter, Copilot.Sources.<SourceName>.ApiFlows.Responses.OfferDetailsForOptimizationFlowResponse>,
	Copilot.CommonDataHolders.Results.TransportEvent.ItineraryOfferContainer>`.

Use `Copilot.CommonDataHolders.IDomainConverter<
	Copilot.Source.Services.ResultRaw<Copilot.Source.Parameters.OfferPriceFlowResponseConverterParameter<Copilot.Sources.<SourceName>.Services.Common.Models.ExternalPricingReference>, Copilot.Sources.<SourceName>.ApiFlows.Responses.OfferPriceFlowResponse>,
	Copilot.CommonDataHolders.Results.TransportEvent.ItineraryOffersContainerSet>`
as the injected dependency (refer to it as `OfferPriceFlowResponseConverter`).

Implementation requirements:

- Use the injected `OfferPriceFlowResponseConverter` to perform the mapping.
- Validate the incoming result and the converter output.
- Return the single `Copilot.CommonDataHolders.Results.TransportEvent.ItineraryOfferContainer`
	from the validated result.

Ensure `Copilot.Sources.<SourceName>.Parameters.OfferDetailsForOptimizationParameter`
and `Copilot.Sources.<SourceName>.ApiFlows.Responses.OfferDetailsForOptimizationFlowResponse`
contain the properties needed for this conversion.

---

# OfferDetailsForOptimizationFlow implementation

Responsibilities

- Use OfferDetailsForOptimizationParameter to build the source offer-details request.

- Call the source’s offer details API using IApiClient / IApiClientFlow.

- Populate OfferDetailsForOptimizationFlowResponse with the raw result.

The flow is intentionally minimal and fast:

- No price refresh or extra enrichment.

- Just enough data to construct a correct ItineraryOfferContainer.

Conventions

