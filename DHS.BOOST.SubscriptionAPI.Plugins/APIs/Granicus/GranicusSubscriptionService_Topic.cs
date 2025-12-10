using System;

namespace DHS.BOOST.SubscriptionAPI.Granicus
{
	public partial class GranicusSubscriptionService
		: GranicusSubscriptionServiceBase, ISubscriptionService
	{
		/// <summary>
		/// Creates a new topic in the Granicus system.
		/// Throws an exception if the request fails.
		/// </summary>
		/// <param name="productId"></param>
		/// <returns>bool</returns>
		public bool AddProduct(string productId)
		{
			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			var url = GetTopicUrl();
			var topic = new GranicusTopic
			{
				Code = productId,
				Name = productId,
				ShortName = productId,
				PagewatchEnabled = false,
				Visibility = "Listed"
			};

			return Add<GranicusTopic>(url, topic);
		}

		/// <summary>
		/// Deletes an existing topic from the Granicus system identified by the specified topic/product ID.
		/// Returns true if the topic was successfully deleted; otherwise, returns false.
		/// </summary>
		/// <param name="productId"></param>
		/// <returns>bool</returns>
		public bool RemoveProduct(string productId)
		{
			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			var url = GetTopicUrl(productId);

			return Remove<GranicusTopic>(url);
		}

		/// <summary>
		/// Checks whether a topic exists in the Granicus system for the specified topic/product ID.
		/// Returns true if the topic exists; otherwise, returns false.
		/// </summary>
		/// <param name="productId"></param>
		/// <returns>bool</returns>
		public bool CheckProduct(string productId)
		{
			if (string.IsNullOrWhiteSpace(productId))
				throw new ArgumentNullException(nameof(productId));

			var url = GetTopicUrl(productId);

			return CheckExist<GranicusTopic>(url);
		}

		private string GetTopicUrl(string topicCode = null)
			=> topicCode == null
				? $"{BaseUrl}/api/account/{AccountCode}/topics.xml"
				: $"{BaseUrl}/api/account/{AccountCode}/topics/{topicCode}.xml";

	}
}
