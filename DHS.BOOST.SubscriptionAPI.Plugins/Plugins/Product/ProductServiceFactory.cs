using Microsoft.Xrm.Sdk;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Factory class responsible for creating concrete <see cref="IProductService"/> implementations
	/// based on a JSON configuration string.  
	/// Supports multiple provider types, including Granicus, and defaults to a mock implementation
	/// when the provider type is unrecognized.
	/// </summary>
	/// <remarks>
	/// The factory validates the configuration structure and delegates provider-specific construction
	/// to <see cref="ProviderServiceFactoryBase{TService}.CreateFromConfig"/>.
	/// </remarks>
	public class ProductServiceFactory : ProviderServiceFactoryBase<IProductService>
	{
		public ProductServiceFactory(IOrganizationService orgService)
			: base(orgService) { }

		protected override IProductService CreateFromConfig(ProviderConfig settings)
		{
			switch (settings.ProviderType.ToLowerInvariant())
			{
				case "granicus":
					if (string.IsNullOrWhiteSpace(settings.ApiUrl))
						throw new ArgumentException("ApiUrl must be set for Granicus provider.");

					if (string.IsNullOrWhiteSpace(settings.AccountCode))
						throw new ArgumentException("AccountCode must be set for Granicus provider.");

					return new Granicus.GranicusTopicService(
						settings.ApiUrl,
						settings.AccountCode,
						settings.Username,
						settings.Password,
						settings.IgnoreSslErrors,
						null);

				default:
					return new Mock.MockProductService();
			}
		}
	}
}
