using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Base for subscriber-related Custom API plugins.
	/// Initializes SubscriberService and resolves Subscriber details.
	/// </summary>
	public abstract class SubscriberPluginBase : CustomApiPluginBase
	{
		protected string SubscriberId { get; private set; }
	
		protected SubscriberPluginBase(string jsonConfig = null)
			: base(jsonConfig) { }

		public override void InternalExecute()
		{
			RetrieveSubscriberRecord(TargetRef);
		}

		/// <summary>
		/// Retrieves the subscriber's email address and product name associated with the given subscription record.
		/// </summary>
		/// <exception cref="InvalidPluginExecutionException"></exception>
		private void RetrieveSubscriberRecord(EntityReference targetRef)
		{
			if (targetRef == null)
				throw new InvalidPluginExecutionException("EmailAddress Target reference is null.");

			TracingService.Trace("[SubscriberPluginBase] Retrieving email address record...");

			var emailAddressRecord = OrganizationService.Retrieve(
				targetRef.LogicalName,
				targetRef.Id,
				new ColumnSet("boost_name", "boost_emailaddress"))
				?? throw new InvalidPluginExecutionException("Email address not found.");

			SubscriberId = emailAddressRecord.GetAttributeValue<string>("boost_emailaddress") ?? "No email address";

			TracingService.Trace("[SubscriberPluginBase] SubscriberId={0}", SubscriberId);
		}
	}
}
