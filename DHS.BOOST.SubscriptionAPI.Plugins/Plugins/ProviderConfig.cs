using System.Text.Json.Serialization;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	public class ProviderConfig
	{
		[JsonPropertyName("providerType")]
		public string ProviderType { get; set; }

		[JsonPropertyName("apiUrl")]
		public string ApiUrl { get; set; }

		[JsonPropertyName("accountCode")]
		public string AccountCode { get; set; }

		[JsonPropertyName("username")]
		public string Username { get; set; }

		[JsonPropertyName("password")]
		public string Password { get; set; }

		[JsonPropertyName("ignoreSslErrors")]
		public bool IgnoreSslErrors { get; set; }
	}
}
