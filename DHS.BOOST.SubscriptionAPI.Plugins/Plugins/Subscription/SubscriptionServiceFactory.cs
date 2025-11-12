using DHS.BOOST.SubscriptionAPI.Plugins;
using Microsoft.Xrm.Sdk;
using System;
using System.Text.Json;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Factory class responsible for creating concrete <see cref="ISubscriptionService"/> instances
	/// based on configuration provided as a JSON string.
	/// </summary>
	public class SubscriptionServiceFactory
	{
		private readonly IOrganizationService _organizationService;

		/// <summary>
		/// Initializes a new instance of the <see cref="SubscriptionServiceFactory"/> class.
		/// </summary>
		/// <param name="organizationService">Dynamics 365 organization service used for CRM operations.</param>
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="organizationService"/> is null.</exception>
		public SubscriptionServiceFactory(IOrganizationService organizationService)
		{
			_organizationService = organizationService ?? throw new ArgumentNullException(nameof(organizationService));
		}

		/// <summary>
		/// Creates an <see cref="ISubscriptionService"/> implementation based on the specified configuration.
		/// </summary>
		/// <param name="jsonConfig">
		/// A JSON configuration string describing the subscription provider and its connection details.
		/// Example:
		/// <code>
		/// {
		///   "providerType": "Granicus",
		///   "apiUrl": "https://example.com",
		///   "apiKey": "secret-key"
		/// }
		/// </code>
		/// </param>
		/// <returns>
		/// A concrete implementation of <see cref="ISubscriptionService"/> corresponding to the specified provider.
		/// Defaults to <see cref="MockSubscription"/> if the provider type is unknown.
		/// </returns>
		/// <exception cref="ArgumentException">Thrown when <paramref name="jsonConfig"/> is invalid or missing required fields.</exception>
		public ISubscriptionService Create(string jsonConfig)
		{
			if (string.IsNullOrWhiteSpace(jsonConfig))
				throw new ArgumentException("Configuration string cannot be null or empty.", nameof(jsonConfig));

			ProviderConfig settings;

			try
			{
				settings = JsonSerializer.Deserialize<ProviderConfig>(jsonConfig);
			}
			catch (JsonException ex)
			{
				throw new ArgumentException("Invalid JSON configuration format.", ex);
			}

			if (settings == null || string.IsNullOrWhiteSpace(settings.ProviderType))
				throw new ArgumentException("ProviderType must be specified in configuration.");

			switch (settings.ProviderType.ToLowerInvariant())
			{
				case "granicus":
					var apiUrl = settings.ApiUrl?.Trim();
					var apiKey = settings.ApiKey?.Trim();

					if (string.IsNullOrWhiteSpace(apiUrl))
						throw new ArgumentException("ApiUrl must be set for Granicus provider.");
					if (string.IsNullOrWhiteSpace(apiKey))
						throw new ArgumentException("ApiKey must be set for Granicus provider.");

					return new Granicus.GranicusSubscriptionService(apiUrl, apiKey);

				default:
					return new Mock.MockSubscriptionService();
			}
		}
	}
}
