namespace DHS.BOOST.SubscriptionAPI.Mock
{
	/// <summary>
	/// Implements <see cref="IProductService"/> for Mock API.
	/// </summary>
	public class MockProductService : IProductService
	{
		public MockProductService() { }

		public bool AddProduct(string productId)
		{
			return true;
		}

		public bool RemoveProduct(string productId)
		{
			return true;
		}

		public bool CheckProduct(string productId)
		{
			return true;
		}
	}
}
