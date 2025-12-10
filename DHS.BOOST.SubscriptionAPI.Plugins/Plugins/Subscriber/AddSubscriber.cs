using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Custom API plugin that subscribes a user to the system.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The plugin expects a bound <c>boost_emailaddress</c> entity reference in the <c>Target</c> parameter
	/// and writes operation results to the following output parameters:
	/// </para>
	/// <list type="bullet">
	///   <item><c>success</c> (Boolean): Indicates whether the provider operation succeeded.</item>
	///   <item><c>message</c> (String): Contains a descriptive message about the operation result.</item>
	/// </list>
	/// </remarks>
	public class AddSubscriber : SubscriberPluginBase
	{
		public AddSubscriber(string jsonConfig = null)
			: base(jsonConfig) { }

		/// <summary>
		/// Executes the "Add Subscriber" custom action for the configured subscriber provider.
		/// </summary>
		public override void Execute(IServiceProvider serviceProvider)
		{
			bool success = false;
			string message = string.Empty;

			try
			{
				base.Execute(serviceProvider);

				TracingService.Trace("[AddSubscriber] SubscriberId={0}", SubscriberId);

				success = SubscriptionService.AddSubscriber(SubscriberId);

				message = success
					? $"Subscriber '{SubscriberId}' was successfully added."
					: $"Provider failed to add subscriber '{SubscriberId}'.";
			}
			catch (Exception ex)
			{
				message = $"Error adding subscriber: {ex.Message}";
				TracingService.Trace("[AddSubscriber] Exception: {0}", ex);
			}
			finally
			{
				Context.OutputParameters["success"] = success;
				Context.OutputParameters["message"] = message;
				TracingService.Trace("[AddSubscriber] Completed: success={0}, message={1}", success, message);
			}
		}
	}
}