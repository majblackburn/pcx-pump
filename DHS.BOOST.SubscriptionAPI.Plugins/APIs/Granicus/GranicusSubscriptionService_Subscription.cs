using System;
using System.Net.Http;

namespace DHS.BOOST.SubscriptionAPI.Granicus
{
	public partial class GranicusSubscriptionService
		: GranicusSubscriptionServiceBase, ISubscriptionService
	{
		public GranicusSubscriptionService(
			string baseUrl, 
			string accountCode, 
			string username, 
			string password,
			bool ignoreSslErrors, 
			HttpClient httpClient)
			: base(baseUrl, accountCode, username, password, ignoreSslErrors, httpClient) { }

		/// <summary>
		/// Add a new subscriber to a given product.
		/// </summary>
		/// <param name="subscriberId"></param>
		/// <param name="productId"></param>
		/// <returns>bool</returns>
		/// <exception cref="ArgumentNullException"></exception>
		public bool AddSubscription(string subscriberId, string productId)
		{
			if (string.IsNullOrWhiteSpace(subscriberId))
				throw new ArgumentNullException(nameof(subscriberId));

			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			var url = GetSubscriptionUrl();
			var subscription = new GranicusSubscription
			{
				SubscriberId = subscriberId,
				TopicCode = productId
			};

			return Add<GranicusSubscription>(url, subscription);
		}

		/// <summary>
		/// Removing an existing subscriber from a specified product.
		/// Returns true if the subscriber was successfully removed; otherwise, returns false.
		/// </summary>
		/// <param name="subscriberId"></param>
		/// <param name="productId"></param>
		/// <returns>bool</returns>
		public bool RemoveSubscription(string subscriberId, string productId)
		{
			if (string.IsNullOrWhiteSpace(subscriberId))
				throw new ArgumentNullException(nameof(subscriberId));

			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			var url = GetSubscriptionUrl(productId);

			return Remove<GranicusSubscription>(url);
		}

		/// <summary>
		/// Verify whether a subscriber has a subscription to a given product.
		/// Returns true if the subscriber has a subscription to a product; otherwise, returns false.
		/// </summary>
		/// <param name="subscriberId"></param>
		/// <param name="productId"></param>
		/// <returns>bool</returns>
		public bool CheckSubscription(string subscriberId, string productId)
		{
			if (string.IsNullOrWhiteSpace(subscriberId))
				throw new ArgumentNullException(nameof(subscriberId));

			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			var url = GetSubscriptionUrl(productId);

			return CheckExist<GranicusSubscription>(url);
		}

		protected string GetSubscriptionUrl(string topicCode = null)
			=> topicCode == null
				? $"{BaseUrl}/api/account/{AccountCode}/topics.xml"
				: $"{BaseUrl}/api/account/{AccountCode}/topics/{topicCode}.xml";
	}
}
