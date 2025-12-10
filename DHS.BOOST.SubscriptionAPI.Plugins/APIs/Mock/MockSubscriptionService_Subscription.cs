namespace DHS.BOOST.SubscriptionAPI.Mock
{
	public partial class MockSubscriptionService : ISubscriptionService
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
