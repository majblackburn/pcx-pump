using Microsoft.Xrm.Sdk;
using System;
using System.Text.Json;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Provides a shared base implementation for factories that construct service instances
	/// using a JSON-based <see cref="ProviderConfig"/> definition.  
	/// This class handles JSON parsing, configuration validation, and defines the
	/// template method used by concrete provider factories.
	/// </summary>
	/// <typeparam name="TService">
	/// The service interface type produced by the factory (e.g., <c>IProductService</c> or <c>ISubscriptionService</c>).
	/// </typeparam>
	/// <remarks>
	/// Concrete factories override <see cref="CreateFromConfig"/> to return the service implementation
	/// associated with the specified provider type.
	/// </remarks>
	public abstract class ProviderServiceFactoryBase<TService>
	{
		protected readonly IOrganizationService OrganizationService;

		protected ProviderServiceFactoryBase(IOrganizationService organizationService)
		{
			OrganizationService = organizationService
				?? throw new ArgumentNullException(nameof(organizationService));
		}

		protected ProviderConfig ParseConfig(string jsonConfig)
		{
			if (string.IsNullOrWhiteSpace(jsonConfig))
				throw new ArgumentException("Configuration string cannot be null or empty.", nameof(jsonConfig));

			try
			{
				var config = JsonSerializer.Deserialize<ProviderConfig>(jsonConfig);

				if (config == null || string.IsNullOrWhiteSpace(config.ProviderType))
					throw new ArgumentException("ProviderType must be specified in configuration.");

				return config;
			}
			catch (JsonException ex)
			{
				throw new ArgumentException("Invalid JSON configuration format.", ex);
			}
		}

		/// <summary>
		/// Implemented by child classes to map provider type → concrete implementation.
		/// </summary>
		protected abstract TService CreateFromConfig(ProviderConfig config);

		/// <summary>
		/// Template method - shared Create() logic.
		/// </summary>
		public TService Create(string jsonConfig)
		{
			var config = ParseConfig(jsonConfig);
			return CreateFromConfig(config);
		}
	}
}
