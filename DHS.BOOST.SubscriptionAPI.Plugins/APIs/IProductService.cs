namespace DHS.BOOST.SubscriptionAPI
{
	/// <summary>
	/// Defines generic operations for managing subscription products across different providers.
	/// </summary>
	public interface IProductService
	{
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
	}
}
