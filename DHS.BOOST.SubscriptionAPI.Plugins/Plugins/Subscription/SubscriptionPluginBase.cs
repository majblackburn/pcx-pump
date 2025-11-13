using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Linq;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Provides a common base for subscription-related Custom API plugins.
	/// Handles core initialization, entity resolution, and subscription context setup for derived classes.
	/// </summary>
	/// <remarks>
	/// This base class:
	/// - Initializes plugin context, tracing, and organization services.
	/// - Creates an <see cref="ISubscriptionService"/> provider via <see cref="SubscriptionServiceFactory"/>.
	/// - Validates and retrieves the target <c>boost_subscription</c> record,
	///   resolving the associated product (<see cref="ProductId"/>) and subscriber email (<see cref="SubscriberId"/>).
	/// Derived plugins should call <see cref="Execute(IServiceProvider)"/> on the base
	/// and use the resolved data to perform provider-specific actions (e.g., add, remove, or verify subscriptions).
	/// </remarks>
	public abstract class SubscriptionPluginBase : CustomApiPluginBase
	{
		protected ISubscriptionService SubscriptionService { get; private set; }
		protected string SubscriberId { get; private set; }
		protected string ProductId { get; private set; }

		protected SubscriptionPluginBase(string configJson = null)
		{
			base.Config = configJson;
		}

		/// <summary>
		/// Executes the core setup for subscription-related Custom API plugins.
		/// </summary>
		/// <remarks>
		/// Initializes services, constructs the subscription provider,
		/// validates the target entity, and retrieves subscriber and product details.
		/// Derived plugins should call <c>base.Execute(serviceProvider)</c> before running their own logic.
		/// Throws <see cref="InvalidPluginExecutionException"/> if any required data is missing.
		/// </remarks>
		public override void Execute(IServiceProvider serviceProvider)
		{
			base.Execute(serviceProvider);

			// Only create SubscriptionService if it hasn't been injected
			if (SubscriptionService == null)
			{
				var factory = new SubscriptionServiceFactory(Service);
				SubscriptionService = factory.Create(base.Config)
					?? throw new InvalidPluginExecutionException("Failed to initialize ISubscriptionService provider.");
			}
			TracingService.Trace($"Subscription Service Provider: {SubscriptionService.GetType()}");

			RetrieveSubscriptionRecord(base.TargetRef);
		}

		/// <summary>
		/// Retrieves the subscriber's email address and product name associated with the given subscription record.
		/// </summary>
		/// <exception cref="InvalidPluginExecutionException"></exception>
		private void RetrieveSubscriptionRecord(EntityReference targetRef)
		{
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

			// Expand related boost_emailaddress (left outer join)
			var emailLink = query.AddLink("boost_emailaddress", "boost_emailaddressid", "boost_emailaddressid", JoinOperator.LeftOuter);
			emailLink.Columns = new ColumnSet("boost_name", "boost_emailaddress");
			emailLink.EntityAlias = "email";

			// Expand related boost_product (left outer join)
			var productLink = query.AddLink("boost_product", "boost_productid", "boost_productid", JoinOperator.LeftOuter);
			productLink.Columns = new ColumnSet("boost_name");
			productLink.EntityAlias = "product";

			TracingService.Trace($"Executing subscription query.");

			var subscription = Service.RetrieveMultiple(query).Entities.FirstOrDefault()
				?? throw new InvalidPluginExecutionException("Unable to retrieve subscription record.");

			// Extract subscriber's email address
			var subscriberEmailRef = subscription.GetAttributeValue<EntityReference>("boost_emailaddressid");
			SubscriberId = subscription.GetAttributeValue<AliasedValue>("email.boost_emailaddress")?.Value as string;

			if (string.IsNullOrWhiteSpace(SubscriberId))
				throw new InvalidPluginExecutionException($"No email address found for the subscriber.");

			TracingService.Trace($"SubscriberId: {subscriberEmailRef?.Id}, Email Address: {SubscriberId}");

			// Extract product name
			var productRef = subscription.GetAttributeValue<EntityReference>("boost_productid");
			ProductId = subscription.GetAttributeValue<AliasedValue>("product.boost_name")?.Value as string;

			if (string.IsNullOrWhiteSpace(ProductId))
				throw new InvalidPluginExecutionException($"No product name found.");

			TracingService.Trace($"ProductId: {productRef?.Id}, Product Name: {ProductId}");
		}

#if DEBUG
		/// <summary>
		/// Test-only setter for injecting a mocked SubscriptionService.
		/// </summary>
		public void SetSubscriptionServiceForTest(ISubscriptionService subscription)
		{
			SubscriptionService = subscription;
		}
#endif

	}
}
