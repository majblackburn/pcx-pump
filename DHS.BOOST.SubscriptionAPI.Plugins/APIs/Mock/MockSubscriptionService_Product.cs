namespace DHS.BOOST.SubscriptionAPI.Mock
{
	public partial class MockSubscriptionService : ISubscriptionService
	{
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
