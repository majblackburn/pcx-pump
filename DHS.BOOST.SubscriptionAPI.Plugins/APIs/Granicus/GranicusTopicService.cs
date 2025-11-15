using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;

namespace DHS.BOOST.SubscriptionAPI.Granicus
{
	public class GranicusTopicService : GranicusServiceBase, IProductService
	{
		public GranicusTopicService(
			string baseUrl,
			string accountCode,
			string username,
			string password,
			bool ignoreSslErrors,
			HttpClient httpClient)
			: base(baseUrl, accountCode, username, password, ignoreSslErrors, httpClient) { }

		/// <summary>
		/// Creates a new topic in the Granicus system using the specified topic/product ID.
		/// Sends an XML payload according to the Granicus API specification.
		/// Throws an exception if the request fails.
		/// </summary>
		public bool AddProduct(string productId)
		{
			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			var url = GetTopicsUrl();

			// Build XML payload
			var topic = GranicusHelper.CreateGranicusTopic(productId);
			var topicXml = GranicusHelper.SerializeTopic(topic);
			var content = new StringContent(topicXml, Encoding.UTF8, "application/xml");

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
					throw new Exception($"Failed to add product '{productId}'. Status: {(int)response.StatusCode}. Response: {error}");
				}
			}
		}

		/// <summary>
		/// Deletes an existing topic from the Granicus system identified by the specified topic/product ID.
		/// Returns true if the topic was successfully deleted; otherwise, returns false.
		/// </summary>
		public bool RemoveProduct(string productId)
		{
			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			var url = GetTopicsUrl(productId);

			using (var request = new HttpRequestMessage(HttpMethod.Delete, url))
			{
				using (var response = Client.SendAsync(request).GetAwaiter().GetResult())
				{
					return response.IsSuccessStatusCode;
				}
			}
		}

		/// <summary>
		/// Checks whether a topic exists in the Granicus system for the specified topic/product ID.
		/// Returns true if the topic exists and is accessible; otherwise, returns false.
		/// </summary>
		public bool CheckProduct(string productId)
		{
			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			var url = GetTopicsUrl(productId);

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
