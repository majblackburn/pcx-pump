using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Custom API plugin that subscribes a user to a product.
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
	public class AddSubscription : SubscriptionPluginBase
	{
		public AddSubscription(string jsonConfig = null)
			: base(jsonConfig) { }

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

				TracingService.Trace("[AddSubscription] SubscriberId={0}, ProductId={1}", SubscriberId, ProductId);

				success = SubscriptionService.AddSubscription(SubscriberId, ProductId);

				message = success
					? $"Subscriber '{SubscriberId}' was successfully added to product '{ProductId}'."
					: $"Provider failed to add subscriber '{SubscriberId}' to product '{ProductId}'.";
			}
			catch (Exception ex)
			{
				message = $"Error adding subscription: {ex.Message}";
				TracingService.Trace("[AddSubscription] Exception: {0}", ex);
			}
			finally
			{
				Context.OutputParameters["success"] = success;
				Context.OutputParameters["message"] = message;
				TracingService.Trace("[AddSubscription] Completed: success={0}, message={1}", success, message);
			}
		}
	}
}