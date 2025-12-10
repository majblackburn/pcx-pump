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
	public class GranicusSubscriptionServiceBase
	{
		protected readonly HttpClient Client;
		protected string BaseUrl { get; }
		protected string AccountCode { get; }

		public GranicusSubscriptionServiceBase(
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

		/// <summary>
		/// Creates a new object in the Granicus system.
		/// Sends an XML payload according to the Granicus API specification.
		/// Throws an exception if the request fails.
		/// </summary>
		/// <param name="url">URL of an object.</param>
		/// <param name="obj">An object to be added/created.</param>
		/// <returns>bool</returns>
		/// <exception cref="Exception"></exception>
		protected bool Add<T>(string url, object obj)
		{
			// Build XML payload
			var contentXml = GranicusHelper.Serialize<T>(obj);
			var content = new StringContent(contentXml, Encoding.UTF8, "application/xml");

			using (var request = new HttpRequestMessage(HttpMethod.Post, url))
			{
				request.Headers.Accept.Clear();
				request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/xml"));
				request.Content = content;

				using (var response = Client.SendAsync(request).GetAwaiter().GetResult())
				{
					if (response.IsSuccessStatusCode)
						return true;

					string error = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
					throw new Exception($"Failed to add. Status: {(int)response.StatusCode}. Response: {error}");
				}
			}
		}

		/// <summary>
		/// Deletes an existing object from the Granicus system.
		/// Returns true if the object was successfully deleted; otherwise, returns false.
		/// </summary>
		/// <param name="url">URL of an object.</param>
		/// <returns>bool</returns>
		protected bool Remove<T>(string url)
		{
			using (var request = new HttpRequestMessage(HttpMethod.Delete, url))
			{
				using (var response = Client.SendAsync(request).GetAwaiter().GetResult())
				{
					return response.IsSuccessStatusCode;
				}
			}
		}

		/// <summary>
		/// Checks whether an object exists in the Granicus system.
		/// Returns true if the topic exists and is accessible; otherwise, returns false.
		/// </summary>
		/// <param name="url">URL of an object.</param>
		/// <returns>bool</returns>
		protected bool CheckExist<T>(string url)
		{
			using (var request = new HttpRequestMessage(HttpMethod.Get, url))
			{
				using (var response = Client.SendAsync(request).GetAwaiter().GetResult())
				{
					return response.IsSuccessStatusCode;
				}
			}
		}
	}
}