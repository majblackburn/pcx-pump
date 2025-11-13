
namespace DHS.BOOST.SubscriptionAPI.Granicus
{
	public class GranicusSubscriptionService : ISubscriptionService
	{
		private readonly string _apiBaseUrl;
		private readonly string _apiKey;

		public GranicusSubscriptionService(string apiBaseUrl, string apiKey)
		{
			_apiBaseUrl = apiBaseUrl;
			_apiKey = apiKey;
		}

		public bool AddSubscription(string subscriberId, string productId)
		{
			return true;
		}

		public bool RemoveSubscription(string subscriberId, string productId)
		{
			return true;
		}

		public bool CheckSubscription(string subscriberId, string productId)
		{
			return true;
		}
	}
}
