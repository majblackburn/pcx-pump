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
	/// - Creates an <see cref="ISubscription"/> provider via <see cref="SubscriptionFactory"/>.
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
		protected ISubscription SubscriptionService { get; private set; }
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
				string config = _subscriptionConfigJson ??
								EnvironmentHelper.GetVariableValue(Service, "boost_SUBSCRIPTION_CONFIG") ??
								throw new InvalidPluginExecutionException("Environment variable 'boost_SUBSCRIPTION_CONFIG' is required.");
				SubscriptionFactory factory = new SubscriptionFactory(Service);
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

			// Retrieve the subscription record and related product and customer
			var query = new QueryExpression(targetRef.LogicalName)
			{
				ColumnSet = new ColumnSet("boost_customerid", "boost_productid"),
				Criteria =
				{
					Conditions =
					{
						new ConditionExpression("boost_subscriptionid", ConditionOperator.Equal, targetRef.Id)
					}
				}
			};

			// Expand related boost_product (left outer join)
			var productLink = query.AddLink("boost_product", "boost_productid", "boost_productid", JoinOperator.LeftOuter);
			productLink.Columns = new ColumnSet("boost_name");
			productLink.EntityAlias = "product";

			// Expand related boost_emailaddress (left outer join)
			var emailLink = query.AddLink("boost_emailaddress", "boost_emailaddressid", "boost_emailaddressid", JoinOperator.LeftOuter);
			emailLink.Columns = new ColumnSet("boost_name", "boost_emailaddress");
			emailLink.EntityAlias = "email";

			TracingService.Trace($"Executing subscription query: {query}");
			var subscription = Service.RetrieveMultiple(query).Entities.FirstOrDefault()
				?? throw new InvalidPluginExecutionException("Unable to retrieve subscription record.");

			// Extract product/topic
			var productRef = subscription.GetAttributeValue<EntityReference>("boost_productid");
			TopicId = subscription.GetAttributeValue<AliasedValue>("product.boost_name")?.Value as string;
			TracingService.Trace($"ProductRef: {productRef?.Id}, Product Name/Topic ID: {TopicId}");

			// Determine customer type (Account or Contact)
			var customerRef = subscription.GetAttributeValue<EntityReference>("boost_customerid") 
				?? throw new InvalidPluginExecutionException("Subscription must have a customer.");
			TracingService.Trace($"Customer: {customerRef.LogicalName} ({customerRef.Id})");

			string email = null;
			string fullname;

			if (customerRef.LogicalName == "contact")
			{
				// Directly retrieve contact email
				var contact = Service.Retrieve("contact", customerRef.Id, new ColumnSet("emailaddress1", "fullname"));
				email = contact.GetAttributeValue<string>("emailaddress1");
				fullname = contact.GetAttributeValue<string>("fullname");
				TracingService.Trace($"Contact email: {email}, name: {fullname}");
			}
			else if (customerRef.LogicalName == "account")
			{
				// If boost_emailaddressid is linked, prefer that
				var emailRef = subscription.GetAttributeValue<EntityReference>("boost_emailaddressid");
				if (emailRef != null)
				{
					email = subscription.GetAttributeValue<AliasedValue>("email.boost_emailaddress")?.Value as string;
					fullname = "(no name)";
					TracingService.Trace($"Email reference found: {emailRef.Id}, Email: {email}, Name: {fullname}");
				}

				// If no explicit email, try the first affiliation
				if (string.IsNullOrWhiteSpace(email))
				{
					TracingService.Trace("No email reference found — checking contact affiliations...");

					var affiliationQuery = new QueryExpression("boost_contactaffiliation")
					{
						ColumnSet = new ColumnSet("boost_contactid"),
						Criteria = new FilterExpression
						{
							Conditions =
							{
								new ConditionExpression("boost_organizationid", ConditionOperator.Equal, customerRef.Id)
							}
						},
						Orders =
						{
							// Optional: prioritize most recent or active affiliations
							new OrderExpression("createdon", OrderType.Descending)
						},
						TopCount = 1
					};

					var affiliation = Service.RetrieveMultiple(affiliationQuery).Entities.FirstOrDefault();
					if (affiliation == null)
					{
						TracingService.Trace("No contact affiliations found.");
					}
					else
					{
						var contactRef = affiliation.GetAttributeValue<EntityReference>("boost_contactid");
						if (contactRef != null)
						{
							var contact = Service.Retrieve("contact", contactRef.Id, new ColumnSet("emailaddress1", "fullname"));
							email = contact.GetAttributeValue<string>("emailaddress1");
							fullname = contact.GetAttributeValue<string>("fullname");
							TracingService.Trace($"Affiliation found -> Contact: {fullname ?? "(no name)"}, Email: {email ?? "(no email)"}");
						}
						else
						{
							TracingService.Trace("Affiliation found but missing boost_contactid.");
						}
					}
				}
			}
		
			SubscriberId = email;

			if (string.IsNullOrWhiteSpace(SubscriberId))
				throw new InvalidPluginExecutionException("No email found for the customer (contact or account).");

			if (string.IsNullOrWhiteSpace(TopicId))
				throw new InvalidPluginExecutionException("Product Name/Topic ID (boost_product.boost_name) is required.");

			TracingService.Trace($"Resolved Subscriber ID: {SubscriberId}, Topic ID: {TopicId}");
		}


#if DEBUG
		/// <summary>
		/// Test-only setter for injecting a mocked SubscriptionService.
		/// </summary>
		public void SetSubscriptionServiceForTest(ISubscription subscription)
		{
			SubscriptionService = subscription;
		}
#endif
	}
}
