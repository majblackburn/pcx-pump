using System;

namespace DHS.BOOST.SubscriptionAPI
{
	public static class SubscriptionFactory
	{
		public static ISubscription Create(string secureConfig, string unsecureConfig)
		{
			// Check unsecured and secured config first, then environment variables
			string providerType = GetConfigValue("boost_SUBSCRIPTION_PROVIDER", secureConfig, unsecureConfig)
								  ?? GetEnvironmentVariableValue("boost_SUBSCRIPTION_PROVIDER")
								  ?? "mock";

			ISubscription service;

			switch (providerType.ToLowerInvariant())
			{
				case "granicus":
					var apiBaseUrl = GetConfigValue("boost_GRANICUS_API_URL", secureConfig, unsecureConfig)
									?? GetEnvironmentVariableValue("boost_GRANICUS_API_URL")
									?? throw new ArgumentException("boost_GRANICUS_API_URL is required.");
					var apiKey = GetConfigValue("boost_GRANICUS_API_Key", secureConfig, unsecureConfig)
									?? GetEnvironmentVariableValue("boost_GRANICUS_API_Key")
									?? throw new ArgumentException("boost_GRANICUS_API_Key is required.");
					service = new GranicusSubscription(apiBaseUrl, apiKey);
					break;

				default:
					service = new MockSubscription();
					break;
			}

			return service;
		}

		private static string GetConfigValue(string key, string secureConfig, string unsecureConfig)
		{
			string value = ParseConfigString(key, secureConfig);
			if (!string.IsNullOrWhiteSpace(value))
				return value;

			value = ParseConfigString(key, unsecureConfig);
			return value;
		}

		private static string ParseConfigString(string key, string config)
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

		private static string GetEnvironmentVariableValue(string name)
		{
			return Environment.GetEnvironmentVariable(name);
		}
	}
}
