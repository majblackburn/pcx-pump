namespace DHS.BOOST.SubscriptionAPI
{
	public interface ISubscription
	{
		bool AddSubscriber(string subscriberId, string topicId);
		bool RemoveSubscriber(string subscriberId, string topicId);
		bool CheckSubscriber(string subscriberId, string topicId);
	}
}
