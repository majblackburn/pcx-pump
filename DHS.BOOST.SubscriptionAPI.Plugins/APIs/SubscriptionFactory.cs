using DHS.BOOST.SubscriptionAPI.Plugins;
using Microsoft.Xrm.Sdk;
using System;

namespace DHS.BOOST.SubscriptionAPI
{
	public class SubscriptionFactory
	{
		private readonly IOrganizationService _orgService;

		public SubscriptionFactory(IOrganizationService orgService)
		{
			_orgService = orgService;
		}

		public ISubscription Create(string config)
		{
			// Check the config first, then environment variables
			string providerType = GetConfigValue("boost_SUBSCRIPTION_PROVIDER", config)
								  ?? EnvironmentVariableHelper.GetEnvironmentVariableValue(_orgService, "boost_SUBSCRIPTION_PROVIDER")
								  ?? "mock";

			ISubscription service;

			switch (providerType.ToLowerInvariant())
			{
				case "granicus":
					var apiBaseUrl = GetConfigValue("boost_GRANICUS_API_URL", config)
									?? EnvironmentVariableHelper.GetEnvironmentVariableValue(_orgService, "boost_GRANICUS_API_URL")
									?? throw new ArgumentException("boost_GRANICUS_API_URL is required.");
					var apiKey = GetConfigValue("boost_GRANICUS_API_Key", config)
									?? EnvironmentVariableHelper.GetEnvironmentVariableValue(_orgService, "boost_GRANICUS_API_Key")
									?? throw new ArgumentException("boost_GRANICUS_API_Key is required.");
					service = new GranicusSubscription(apiBaseUrl, apiKey);
					break;

				default:
					service = new MockSubscription();
					break;
			}

			return service;
		}

		private static string GetConfigValue(string key, string config)
		{
			if (string.IsNullOrWhiteSpace(config))
				return null;

			var pairs = config.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
			foreach (var pair in pairs)
			{
				var parts = pair.Split(new[] { '=' }, 2);
				if (parts.Length == 2 && parts[0].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
					return parts[1].Trim();
			}
			return null;
		}
	}
}
