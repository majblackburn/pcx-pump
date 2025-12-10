namespace DHS.BOOST.SubscriptionAPI
{
	/// <summary>
	/// Defines generic operations for managing subscription across different providers.
	/// </summary>
	public interface ISubscriptionService
	{
		#region Product Management

		/// <summary>
		/// Creates a new product in the underlying system.
		/// </summary>
		/// <param name="productId">The unique code or identifier for the product.</param>
		/// <returns><c>true</c> if the product was created successfully; otherwise, <c>false</c>.</returns>
		bool AddProduct(string productId);

		/// <summary>
		/// Removes an existing product from the underlying system.
		/// </summary>
		/// <param name="productId">The unique code or identifier for the product.</param>
		/// <returns><c>true</c> if the product was removed successfully; otherwise, <c>false</c>.</returns>
		bool RemoveProduct(string productId);

		/// <summary>
		/// Checks whether a product with the specified code exists in the underlying system.
		/// </summary>
		/// <param name="productId">The unique code or identifier for the product.</param>
		/// <returns><c>true</c> if the product exists; otherwise, <c>false</c>.</returns>
		bool CheckProduct(string productId);

		#endregion


		#region Subscription Management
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

		#endregion

		#region Subscriber Management
		/// <summary>
		/// Add a subscriber to the underlying system.
		/// </summary>
		/// <param name="subscriberId">The unique identifier of the subscriber.</param>
		/// <returns>
		/// <see langword="true"/> if the subscriber was successfully created; 
		/// otherwise, <see langword="false"/>.
		/// </returns>
		bool AddSubscriber(string subscriberId);

		/// <summary>
		/// Removes a subscriber from the underlying system.
		/// </summary>
		/// <param name="subscriberId">The unique identifier of the subscriber.</param>
		/// <returns>
		/// <see langword="true"/> if the subscriber was successfully removed; 
		/// otherwise, <see langword="false"/>.
		/// </returns>
		bool RemoveSubscriber(string subscriberId);

		/// <summary>
		/// Checks whether a subscriber exists.
		/// </summary>
		/// <param name="subscriberId">The unique identifier of the subscriber.</param>
		/// <returns>
		/// <see langword="true"/> if the subscriber is subscribed to the product; 
		/// otherwise, <see langword="false"/>.
		/// </returns>
		bool CheckSubscriber(string subscriberId);

		#endregion
	}
}
