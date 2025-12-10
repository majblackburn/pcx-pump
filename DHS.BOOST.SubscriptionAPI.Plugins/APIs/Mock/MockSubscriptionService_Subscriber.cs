namespace DHS.BOOST.SubscriptionAPI.Mock
{
	public partial class MockSubscriptionService : ISubscriptionService
	{
		public bool AddSubscriber(string subscriberId)
		{
			return true;
		}

		public bool RemoveSubscriber(string subscriberId)
		{
			return true;
		}

		public bool CheckSubscriber(string subscriberId)
		{
			return true;
		}
	}
}
