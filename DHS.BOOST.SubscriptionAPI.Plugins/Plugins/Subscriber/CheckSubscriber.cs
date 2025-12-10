using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Custom API plugin responsible for verifying whether a subscriber exists in the system.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The plugin expects a bound <c>boost_emailaddress</c> entity reference in the <c>Target</c> parameter
	/// and writes operation results to the following output parameters:
	/// </para>
	/// <list type="bullet">
	///   <item><c>isSubscribed</c> (Boolean): Indicates whether the subscriber exists.</item>
	///   <item><c>message</c> (String): Contains a descriptive message about the operation result.</item>
	/// </list>
	/// </remarks>
	public class CheckSubscriber : SubscriberPluginBase
	{
		public CheckSubscriber(string jsonConfig = null)
			: base(jsonConfig) { }

		/// <summary>
		/// Executes the check operation to determine if a subscriber exists in the system.
		/// </summary>
		public override void Execute(IServiceProvider serviceProvider)
		{	
			bool found = false;
			string message = string.Empty;

			try
			{
				base.Execute(serviceProvider);

				TracingService.Trace("[CheckSubscriber] SubscriberId={0}", SubscriberId);

				found = SubscriptionService.CheckSubscriber(SubscriberId);

				message = found
					? $"Subscriber '{SubscriberId}' is in the system."
					: $"Subscriber '{SubscriberId}' is not in the system'.";
			}
			catch (Exception ex)
			{
				message = $"Error checking subscriber: {ex.Message}";
				TracingService.Trace("[CheckSubscriber] Exception: {0}", ex);
			}
			finally
			{
				Context.OutputParameters["isInSystem"] = found;
				Context.OutputParameters["message"] = message;
				TracingService.Trace("[CheckSubscriber] Completed: isInSystem={0}, message={1}", found, message);
			}
		}
	}
}
