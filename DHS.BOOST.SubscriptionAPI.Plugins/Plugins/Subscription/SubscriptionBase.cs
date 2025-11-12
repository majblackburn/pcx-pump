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
	///   resolving the associated product (<see cref="TopicId"/>) and subscriber email (<see cref="SubscriberId"/>).
	/// Derived plugins should call <see cref="Execute(IServiceProvider)"/> on the base
	/// and use the resolved data to perform provider-specific actions (e.g., add, remove, or verify subscriptions).
	/// </remarks>
	public abstract class SubscriptionBase : IPlugin
	{
		private readonly string _subscriptionConfigJson;
		protected ITracingService TracingService { get; private set; }
		protected IPluginExecutionContext Context { get; private set; }
		protected IOrganizationService Service { get; private set; }
		protected ISubscriptionService SubscriptionService { get; private set; }
		protected Entity Subscription { get; private set; }
		protected string SubscriberId { get; private set; }
		protected string TopicId { get; private set; }

		protected SubscriptionBase(string subscriptionConfigJson = null)
		{
			_subscriptionConfigJson = subscriptionConfigJson;
		}

		/// <summary>
		/// Executes the core setup for subscription-related Custom API plugins.
		/// </summary>
		/// <param name="serviceProvider">The service provider from the plugin runtime.</param>
		/// <param name="boost_SUBSCRIPTION_CONFIG">
		/// A JSON configuration string describing the subscription provider and its connection details 
		/// in the environment variable 'boost_SUBSCRIPTION_CONFIG'.
		/// Example:
		/// <code>
		/// {
		///   "providerType": "Granicus",
		///   "apiUrl": "https://example.com",
		///   "apiKey": "secret-key"
		/// }
		/// </code>
		/// </param>
		/// <remarks>
		/// Initializes services, constructs the subscription provider,
		/// validates the target entity, and retrieves subscriber and product details.
		/// Derived plugins should call <c>base.Execute(serviceProvider)</c> before running their own logic.
		/// Throws <see cref="InvalidPluginExecutionException"/> if any required data is missing.
		/// </remarks>
		public virtual void Execute(IServiceProvider serviceProvider)
		{
			TracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
			Context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
			var serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
			Service = serviceFactory.CreateOrganizationService(Context.UserId);

			// Initialize SubscriptionService from either from a config or environment variable
			// Only create SubscriptionService if it hasn't been injected
			if (SubscriptionService == null)
			{
				string config = _subscriptionConfigJson
					?? EnvironmentHelper.GetVariableValue(Service, "boost_SUBSCRIPTION_CONFIG")
					?? throw new InvalidPluginExecutionException("Environment variable 'boost_SUBSCRIPTION_CONFIG' is required.");
				SubscriptionServiceFactory factory = new SubscriptionServiceFactory(Service);
				SubscriptionService = factory.Create(config)
					?? throw new InvalidPluginExecutionException("Failed to initialize ISubscription provider.");
			}

			TracingService.Trace($"Subscription Service Provider: {SubscriptionService.GetType()}");

			// Validate Target
			if (!Context.InputParameters.Contains("Target"))
				throw new InvalidPluginExecutionException("Bound Custom API requires 'Target' entity reference.");

			var targetRef = Context.InputParameters["Target"] as EntityReference
				?? throw new InvalidPluginExecutionException("Target must be of type EntityReference.");

			TracingService.Trace($"Target Entity: {targetRef.LogicalName} ({targetRef.Id})");

			// Retrieve subscriber and product info
			RetrieveSubscriberAndProductInfo(targetRef);
		}

		/// <summary>
		/// Retrieves the subscriber's email address and product/topic name associated with the given subscription record.
		/// </summary>
		/// <param name="targetRef"></param>
		/// <exception cref="InvalidPluginExecutionException"></exception>
		private void RetrieveSubscriberAndProductInfo(EntityReference targetRef)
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
			TopicId = subscription.GetAttributeValue<AliasedValue>("product.boost_name")?.Value as string;
			
			if (string.IsNullOrWhiteSpace(TopicId))
				throw new InvalidPluginExecutionException($"No product name found.");

			TracingService.Trace($"ProductId: {productRef?.Id}, Product Name: {TopicId}");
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
