namespace DHS.BOOST.SubscriptionAPI.Mock
{
	public class MockSubscriptionService : ISubscriptionService
	{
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
