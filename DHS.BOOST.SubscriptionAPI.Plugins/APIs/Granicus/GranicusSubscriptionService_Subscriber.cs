using System;

namespace DHS.BOOST.SubscriptionAPI.Granicus
{
	public partial class GranicusSubscriptionService
		: GranicusSubscriptionServiceBase, ISubscriptionService
	{
		/// <summary>
		/// Add a new subscriber to the system.
		/// </summary>
		/// <param name="emailAddress"></param>
		/// <returns>bool</returns>
		/// <exception cref="ArgumentNullException"></exception>
		public bool AddSubscriber(string emailAddress)
		{
			if (string.IsNullOrWhiteSpace(emailAddress))
				throw new ArgumentNullException(nameof(emailAddress));

			var url = GetSubscriberUrl();
			var subscriber = new GranicusSubscriber
			{
				Email = emailAddress,
				SendNotifications = false
			};

			return Add<GranicusSubscriber>(url, subscriber);
		}

		/// <summary>
		/// Removing an existing subscriber from the system.
		/// Returns true if the subscriber was successfully removed; otherwise, returns false.
		/// </summary>
		/// <param name="emailAddress"></param>
		/// <returns>bool</returns>
		public bool RemoveSubscriber(string emailAddress)
		{
			if (string.IsNullOrWhiteSpace(emailAddress))
				throw new ArgumentNullException(nameof(emailAddress));

			var url = GetSubscriberUrl(emailAddress).Replace(".xml", "") + "?send_notifications=false";

			return Remove<GranicusSubscriber>(url);
		}

		/// <summary>
		/// Verify whether a subscriber exists in the system.
		/// Returns true if the subscriber exists; otherwise, returns false.
		/// </summary>
		/// <param name="emailAddress"></param>
		/// <returns>bool</returns>
		public bool CheckSubscriber(string emailAddress)
		{
			if (string.IsNullOrWhiteSpace(emailAddress))
				throw new ArgumentNullException(nameof(emailAddress));

			var url = GetSubscriberUrl(emailAddress);

			return CheckExist<GranicusSubscriber>(url);
		}

		protected string GetSubscriberUrl(string emailAddress = null)
		{
			if (string.IsNullOrWhiteSpace(emailAddress))
				return $"{BaseUrl}/api/account/{AccountCode}/subscribers.xml";

			byte[] binaryData = System.Text.Encoding.UTF8.GetBytes(emailAddress);
			string encodedSubscriberId = Convert.ToBase64String(binaryData);
			return $"{BaseUrl}/api/account/{AccountCode}/subscribers/{encodedSubscriberId}.xml";
		}
	}
}
