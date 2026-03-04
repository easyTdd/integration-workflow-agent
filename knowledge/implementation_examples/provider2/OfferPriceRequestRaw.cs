using Copilot.CommonDataHolders.Parameters.Engine.Internal;
using System;
using System.Collections.Generic;

namespace Copilot.Sources.Provider2.Services.OfferDetails.Raw
{
	public record OfferPriceRequestRaw(
		string OfferId,
		string OfferItemId,
		string OwnerCode,
		IReadOnlyList<IPersonParameter> PersonParameters,
		Guid SearchId
	);
}
