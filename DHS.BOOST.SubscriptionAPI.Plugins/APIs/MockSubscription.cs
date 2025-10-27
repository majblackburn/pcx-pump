namespace DHS.BOOST.SubscriptionAPI
{
	public class MockSubscription : ISubscription
	{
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
