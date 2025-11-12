using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Custom API plugin responsible for verifying whether a subscriber is associated with a given topic.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The plugin expects a bound <c>boost_subscription</c> entity reference in the <c>Target</c> parameter
	/// and writes operation results to the following output parameters:
	/// </para>
	/// <list type="bullet">
	///   <item><c>isSubscribed</c> (Boolean): Indicates whether the subscriber is subscribed to the topic.</item>
	///   <item><c>message</c> (String): Contains a descriptive message about the operation result.</item>
	/// </list>
	/// </remarks>
	public class CheckSubscription : SubscriptionBase
	{
		public CheckSubscription(string subscriptionConfigJson = null)
			: base(subscriptionConfigJson) { }

		/// <summary>
		/// Executes the check operation to determine if a subscriber is currently subscribed to a topic.
		/// </summary>
		public override void Execute(IServiceProvider serviceProvider)
		{	
			bool isSubscribed = false;
			string message = string.Empty;

			try
			{
				base.Execute(serviceProvider);

				TracingService.Trace("CheckSubscriber: SubscriberId={0}, TopicId={1}", SubscriberId, TopicId);

				isSubscribed = SubscriptionService.CheckSubscription(SubscriberId, TopicId);

				message = isSubscribed
					? $"Subscriber '{SubscriberId}' is subscribed to topic '{TopicId}'."
					: $"Subscriber '{SubscriberId}' is not subscribed to topic '{TopicId}'.";
			}
			catch (Exception ex)
			{
				message = $"Error checking subscriber: {ex.Message}";
				TracingService.Trace("CheckSubscriber exception: {0}", ex);
			}
			finally
			{
				Context.OutputParameters["isSubscribed"] = isSubscribed;
				Context.OutputParameters["message"] = message;
				TracingService.Trace("CheckSubscriber completed: isSubscribed={0}, message={1}", isSubscribed, message);
			}
		}
	}
}
