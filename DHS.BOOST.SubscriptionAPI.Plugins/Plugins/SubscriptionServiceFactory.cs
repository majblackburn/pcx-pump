using Microsoft.Xrm.Sdk;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Factory class responsible for creating concrete <see cref="ISubscriptionService"/> implementations
	/// using provider information supplied in a JSON configuration string.  
	/// Supports Granicus and falls back to a mock provider if the type is unknown.
	/// </summary>
	/// <remarks>
	/// Common configuration parsing and validation is inherited from
	/// <see cref="ProviderServiceFactoryBase{TService}"/>, while this class provides the
	/// provider-specific construction logic.
	/// </remarks>
	public class SubscriptionServiceFactory : ProviderServiceFactoryBase<ISubscriptionService>
	{
		public SubscriptionServiceFactory(IOrganizationService orgService)
			: base(orgService) { }

		protected override ISubscriptionService CreateFromConfig(ProviderConfig settings)
		{
			switch (settings.ProviderType.ToLowerInvariant())
			{
				case "granicus":
					if (string.IsNullOrWhiteSpace(settings.ApiUrl))
						throw new ArgumentException("ApiUrl must be set for Granicus provider.");

					if (string.IsNullOrWhiteSpace(settings.AccountCode))
						throw new ArgumentException("AccountCode must be set for Granicus provider.");

					return new Granicus.GranicusSubscriptionService(
						settings.ApiUrl,
						settings.AccountCode,
						settings.Username,
						settings.Password,
						settings.IgnoreSslErrors,
						null);

				default:
					return new Mock.MockSubscriptionService();
			}
		}
	}
}
