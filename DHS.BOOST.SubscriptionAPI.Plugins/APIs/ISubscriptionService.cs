namespace DHS.BOOST.SubscriptionAPI
{
	/// <summary>
	/// Defines generic operations for managing subscribers to topics across different providers.
	/// </summary>
	public interface ISubscriptionService
	{
		/// <summary>
		/// Subscribes a specified subscriber to a topic in the underlying system.
		/// </summary>
		/// <param name="subscriberId">The unique identifier of the subscriber.</param>
		/// <param name="topicId">The unique identifier of the topic.</param>
		/// <returns>
		/// <see langword="true"/> if the subscription was successfully created; 
		/// otherwise, <see langword="false"/>.
		/// </returns>
		bool AddSubscription(string subscriberId, string topicId);

		/// <summary>
		/// Removes the subscription for a specified subscriber and topic in the underlying system.
		/// </summary>
		/// <param name="subscriberId">The unique identifier of the subscriber.</param>
		/// <param name="topicId">The unique identifier of the topic.</param>
		/// <returns>
		/// <see langword="true"/> if the subscription was successfully removed; 
		/// otherwise, <see langword="false"/>.
		/// </returns>
		bool RemoveSubscription(string subscriberId, string topicId);

		/// <summary>
		/// Checks whether a subscriber is currently subscribed to a specified topic.
		/// </summary>
		/// <param name="subscriberId">The unique identifier of the subscriber.</param>
		/// <param name="topicId">The unique identifier of the topic.</param>
		/// <returns>
		/// <see langword="true"/> if the subscriber is subscribed to the topic; 
		/// otherwise, <see langword="false"/>.
		/// </returns>
		bool CheckSubscription(string subscriberId, string topicId);
	}
}
