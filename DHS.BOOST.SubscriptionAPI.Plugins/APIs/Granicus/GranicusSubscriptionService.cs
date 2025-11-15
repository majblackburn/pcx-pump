
using System.Net.Http;

namespace DHS.BOOST.SubscriptionAPI.Granicus
{
	public class GranicusSubscriptionService : GranicusServiceBase, ISubscriptionService
	{
		public GranicusSubscriptionService(
			string baseUrl, 
			string accountCode, 
			string username, 
			string password,
			bool ignoreSslErrors, 
			HttpClient httpClient)
			: base(baseUrl, accountCode, username, password, ignoreSslErrors, httpClient) { }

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
