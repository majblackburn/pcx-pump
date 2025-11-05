using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Custom API plugin that subscribes a user to a topic.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The plugin expects a bound <c>boost_subscription</c> entity reference in the <c>Target</c> parameter
	/// and writes operation results to the following output parameters:
	/// </para>
	/// <list type="bullet">
	///   <item><c>success</c> (Boolean): Indicates whether the provider operation succeeded.</item>
	///   <item><c>message</c> (String): Contains a descriptive message about the operation result.</item>
	/// </list>
	/// </remarks>
	public class AddSubscriber : SubscriptionBase
	{
		public AddSubscriber(string subscriptionConfigJson = null)
			: base(subscriptionConfigJson) { }

		/// <summary>
		/// Executes the "Add Subscriber" custom action for the configured subscription provider.
		/// </summary>
		public override void Execute(IServiceProvider serviceProvider)
		{
			bool success = false;
			string message = string.Empty;

			try
			{
				base.Execute(serviceProvider);

				TracingService.Trace("AddSubscriber: Initializing operation for SubscriberId={0}, TopicId={1}", SubscriberId, TopicId);

				success = SubscriptionService.AddSubscriber(SubscriberId, TopicId);

				message = success
					? $"Subscriber '{SubscriberId}' successfully added to topic '{TopicId}'."
					: $"Provider failed to add subscriber '{SubscriberId}' to topic '{TopicId}'.";
			}
			catch (Exception ex)
			{
				message = $"Error adding subscriber: {ex.Message}";
				TracingService.Trace("AddSubscriber exception: {0}", ex);
			}
			finally
			{
				Context.OutputParameters["success"] = success;
				Context.OutputParameters["message"] = message;
				TracingService.Trace("AddSubscriber completed: success={0}, message={1}", success, message);
			}
		}
	}
}