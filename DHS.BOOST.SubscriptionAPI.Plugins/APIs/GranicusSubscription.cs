
namespace DHS.BOOST.SubscriptionAPI
{
	public class GranicusSubscription : ISubscription
	{
		private readonly string _apiBaseUrl;
		private readonly string _apiKey;

		public GranicusSubscription(string apiBaseUrl, string apiKey)
		{
			_apiBaseUrl = apiBaseUrl;
			_apiKey = apiKey;
		}

		public bool AddSubscriber(string subscriberId, string topicId)
		{
			return true;
		}

		public bool RemoveSubscriber(string subscriberId, string topicId)
		{
			return true;
		}

		public bool CheckSubscriber(string subscriberId, string topicId)
		{
			return true;
		}
	}
}
