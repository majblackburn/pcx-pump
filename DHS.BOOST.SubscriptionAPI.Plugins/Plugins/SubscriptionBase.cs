using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Linq;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	public abstract class SubscriptionBase : IPlugin
	{
		private readonly string _unsecureConfig;
		private readonly string _secureConfig;
		protected IPluginExecutionContext Context { get; private set; }
		protected ITracingService TracingService { get; private set; }
		protected ISubscription SubscriptionService { get; private set; }
		protected Entity Subscription { get; private set; }
		protected string SubscriberId { get; private set; }
		protected string TopicId { get; private set; }

		public SubscriptionBase(string unsecureConfig, string secureConfig)
		{
			_unsecureConfig = unsecureConfig;
			_secureConfig = secureConfig;
		}

		public virtual void Execute(IServiceProvider serviceProvider)
		{
			Context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
			TracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));

			var serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
			var orgService = serviceFactory.CreateOrganizationService(Context.UserId);

			// Initialize SubscriptionService
			string config = !string.IsNullOrWhiteSpace(_secureConfig) ? _secureConfig : _unsecureConfig;
			SubscriptionFactory factory = new SubscriptionFactory(orgService);
			SubscriptionService = factory.Create(config)
				?? throw new InvalidPluginExecutionException("Failed to initialize ISubscription provider.");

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
			var subscription = orgService.RetrieveMultiple(query).Entities.FirstOrDefault()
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
				var contact = orgService.Retrieve("contact", customerRef.Id, new ColumnSet("emailaddress1", "fullname"));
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

					var affiliation = orgService.RetrieveMultiple(affiliationQuery).Entities.FirstOrDefault();
					if (affiliation == null)
					{
						TracingService.Trace("No contact affiliations found.");
					}
					else
					{
						var contactRef = affiliation.GetAttributeValue<EntityReference>("boost_contactid");
						if (contactRef != null)
						{
							var contact = orgService.Retrieve("contact", contactRef.Id, new ColumnSet("emailaddress1", "fullname"));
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
	}
}
