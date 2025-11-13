namespace DHS.BOOST.SubscriptionAPI
{
	/// <summary>
	/// Defines generic operations for managing subscribers to products across different providers.
	/// </summary>
	public interface ISubscriptionService
	{
		/// <summary>
		/// Subscribes a specified subscriber to a product in the underlying system.
		/// </summary>
		/// <param name="subscriberId">The unique identifier of the subscriber.</param>
		/// <param name="productId">The unique identifier of the product.</param>
		/// <returns>
		/// <see langword="true"/> if the subscription was successfully created; 
		/// otherwise, <see langword="false"/>.
		/// </returns>
		bool AddSubscription(string subscriberId, string productId);

		/// <summary>
		/// Removes the subscription for a specified subscriber and product in the underlying system.
		/// </summary>
		/// <param name="subscriberId">The unique identifier of the subscriber.</param>
		/// <param name="productId">The unique identifier of the product.</param>
		/// <returns>
		/// <see langword="true"/> if the subscription was successfully removed; 
		/// otherwise, <see langword="false"/>.
		/// </returns>
		bool RemoveSubscription(string subscriberId, string productId);

		/// <summary>
		/// Checks whether a subscriber is currently subscribed to a specified product.
		/// </summary>
		/// <param name="subscriberId">The unique identifier of the subscriber.</param>
		/// <param name="productId">The unique identifier of the product.</param>
		/// <returns>
		/// <see langword="true"/> if the subscriber is subscribed to the product; 
		/// otherwise, <see langword="false"/>.
		/// </returns>
		bool CheckSubscription(string subscriberId, string productId);
	}
}
