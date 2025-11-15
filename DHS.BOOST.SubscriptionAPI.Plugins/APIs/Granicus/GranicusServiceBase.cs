using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;

namespace DHS.BOOST.SubscriptionAPI.Granicus
{
	/// <summary>
	/// Base class for Granicus API services, handling HTTP client setup and authentication.
	/// </summary>
	/// <remarks>
	/// This class initializes an HttpClient with Basic Authentication for accessing the Granicus API.
	/// Derived classes can use the protected Client property to make authenticated requests.
	/// </remarks>	
	public class GranicusServiceBase
	{
		protected readonly HttpClient Client;
		protected string BaseUrl { get; }
		protected string AccountCode { get; }

		public GranicusServiceBase(
			string baseUrl,
			string accountCode,
			string username,
			string password,
			bool ignoreSslErrors = false,
			HttpClient httpClient = null)
		{
			if (string.IsNullOrWhiteSpace(baseUrl))
				throw new ArgumentNullException(nameof(baseUrl));
			if (string.IsNullOrWhiteSpace(accountCode))
				throw new ArgumentNullException(nameof(accountCode));
			if (string.IsNullOrWhiteSpace(username))
				throw new ArgumentNullException(nameof(username));
			if (string.IsNullOrWhiteSpace(password))
				throw new ArgumentNullException(nameof(password));

			BaseUrl = baseUrl.TrimEnd('/');
			AccountCode = accountCode;

			string authToken = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{username}:{password}"));

			var handler = new HttpClientHandler();
			if (ignoreSslErrors)
				handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;

			Client = httpClient ?? new HttpClient(handler);
			Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authToken);
		}

		protected string GetTopicsUrl(string topicCode = null)
			=> topicCode == null
				? $"{BaseUrl}/api/account/{AccountCode}/topics.xml"
				: $"{BaseUrl}/api/account/{AccountCode}/topics/{topicCode}.xml";
	}
}