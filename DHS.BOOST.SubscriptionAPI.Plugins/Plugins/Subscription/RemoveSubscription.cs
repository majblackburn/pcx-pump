using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Custom API plugin responsible for removing an existing subscriber from a specified topic.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The plugin expects a bound <c>boost_subscription</c> entity reference in the <c>Target</c> parameter
	/// and writes operation results to the following output parameters:
	/// </para>
	/// <list type="bullet">
	///   <item><c>success</c> (Boolean): Indicates whether the subscriber was successfully removed from the topic.</item>
	///   <item><c>message</c> (String): Contains a descriptive message about the operation result.</item>
	/// </list>
	/// </remarks>

	public class RemoveSubscription : SubscriptionBase
	{
		public RemoveSubscription(string subscriptionConfigJson = null)
			: base(subscriptionConfigJson) { }

		/// <summary>
		/// Executes the removal of a subscriber from the specified topic.
		/// </summary>
		public override void Execute(IServiceProvider serviceProvider)
		{
			bool success = false;
			string message = string.Empty;

			try
			{
				base.Execute(serviceProvider);

				TracingService.Trace("RemoveSubscriber: SubscriberId={0}, TopicId={1}", SubscriberId, TopicId);

				success = SubscriptionService.RemoveSubscription(SubscriberId, TopicId);

				message = success
					? $"Subscriber '{SubscriberId}' has been successfully removed from topic '{TopicId}'."
					: $"No active subscription found for subscriber '{SubscriberId}' in topic '{TopicId}'.";
			}
			catch (Exception ex)
			{
				message = $"Error removing subscriber: {ex.Message}";
				TracingService.Trace("RemoveSubscriber exception: {0}", ex);
			}
			finally
			{
				Context.OutputParameters["success"] = success;
				Context.OutputParameters["message"] = message;
				TracingService.Trace("RemoveSubscriber completed: success={0}, message={1}", success, message);
			}
		}
	}
}
