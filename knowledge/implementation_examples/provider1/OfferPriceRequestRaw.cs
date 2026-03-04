using Copilot.CommonDataHolders.Parameters.Engine.Internal;
using System;
using System.Collections.Generic;

namespace Copilot.Sources.Provider1.Services.OfferDetails.Raw
{
	public struct OfferPriceRequestRaw
	{
		public OfferPriceRequestRaw(
			string offerId,
			string ownerCode,
			IReadOnlyList<IPersonParameter> personParameters,
			Guid searchId,
			bool retrieveAllOffers)
		{
			OfferId = offerId;
			PersonParameters = personParameters;
			OwnerCode = ownerCode;
			SearchId = searchId;
			RetrieveAllOffers = retrieveAllOffers;
		}

		public string OfferId { get; }
		public string OwnerCode { get; }
		public IReadOnlyList<IPersonParameter> PersonParameters { get; }
		public Guid SearchId { get; }
		public bool RetrieveAllOffers { get; }
	}
}
