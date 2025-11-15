using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Linq;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Base for subscription-related Custom API plugins.
	/// Initializes SubscriptionService and resolves Subscriber + Product details.
	/// </summary>
	public abstract class SubscriptionPluginBase : CustomApiPluginBase
	{
		protected ISubscriptionService SubscriptionService { get; private set; }
		protected string SubscriberId { get; private set; }
		protected string ProductId { get; private set; }
		protected string ProductName { get; private set; }

		protected SubscriptionPluginBase(string jsonConfig = null)
			: base(jsonConfig) { }

		public override void Execute(IServiceProvider serviceProvider)
		{
			base.Execute(serviceProvider);

			// Only create SubscriptionService if it hasn't been injected
			if (SubscriptionService == null)
			{
				var factory = new SubscriptionServiceFactory(OrganizationService);
				SubscriptionService = factory.Create(Config)
					?? throw new InvalidPluginExecutionException("Subscription service provider could not be created.");
			}

			TracingService.Trace("[SubscriptionPluginBase] Provider: {0}", SubscriptionService.GetType().Name);

			RetrieveSubscriptionRecord(TargetRef);
		}

		/// <summary>
		/// Retrieves the subscriber's email address and product name associated with the given subscription record.
		/// </summary>
		/// <exception cref="InvalidPluginExecutionException"></exception>
		private void RetrieveSubscriptionRecord(EntityReference targetRef)
		{
			if (targetRef == null)
				throw new InvalidPluginExecutionException("Subscription Target reference is null.");

			TracingService.Trace("[SubscriptionPluginBase] Retrieving subscription record...");

			var query = new QueryExpression(targetRef.LogicalName)
			{
				ColumnSet = new ColumnSet("boost_emailaddressid", "boost_productid"),
				Criteria =
				{
					Conditions =
					{
						new ConditionExpression("boost_subscriptionid", ConditionOperator.Equal, targetRef.Id)
					}
				}
			};

			var emailLink = query.AddLink("boost_emailaddress", "boost_emailaddressid", "boost_emailaddressid", JoinOperator.LeftOuter);
			emailLink.Columns = new ColumnSet("boost_emailaddress");
			emailLink.EntityAlias = "email";

			var productLink = query.AddLink("boost_product", "boost_productid", "boost_productid", JoinOperator.LeftOuter);
			productLink.Columns = new ColumnSet("boost_name");
			productLink.EntityAlias = "product";

			var subscription = OrganizationService.RetrieveMultiple(query)?.Entities.FirstOrDefault();
			if (subscription == null)
				throw new InvalidPluginExecutionException("Subscription record not found.");

			// Subscriber email
			SubscriberId = subscription.GetAttributeValue<AliasedValue>("email.boost_emailaddress")?.Value as string;
			if (string.IsNullOrWhiteSpace(SubscriberId))
				throw new InvalidPluginExecutionException("Subscriber email address not found.");

			ProductId = subscription.GetAttributeValue<EntityReference>("boost_productid")?.Id.ToString();
			ProductName = subscription.GetAttributeValue<AliasedValue>("product.boost_name")?.Value as string;
			if (string.IsNullOrWhiteSpace(ProductName))
				throw new InvalidPluginExecutionException("Product name not found.");

			TracingService.Trace("[SubscriptionPluginBase] SubscriberId={0}, ProductId={ProductId}, ProductName={1}", SubscriberId, ProductName);
		}

#if DEBUG
		/// <summary>
		/// Test-only setter for injecting a mocked SubscriptionService.
		/// </summary>
		public void SetSubscriptionServiceForTest(ISubscriptionService mock)
			=> SubscriptionService = mock;
#endif

	}
}
