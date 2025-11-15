using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Custom API plugin responsible for removing an existing subscriber from a specified product.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The plugin expects a bound <c>boost_subscription</c> entity reference in the <c>Target</c> parameter
	/// and writes operation results to the following output parameters:
	/// </para>
	/// <list type="bullet">
	///   <item><c>success</c> (Boolean): Indicates whether the subscriber was successfully removed from the product.</item>
	///   <item><c>message</c> (String): Contains a descriptive message about the operation result.</item>
	/// </list>
	/// </remarks>
	public class RemoveSubscription : SubscriptionPluginBase
	{
		public RemoveSubscription(string jsonConfig = null)
			: base(jsonConfig) { }

		/// <summary>
		/// Executes the removal of a subscriber from the specified product.
		/// </summary>
		public override void Execute(IServiceProvider serviceProvider)
		{
			bool success = false;
			string message = string.Empty;

			try
			{
				base.Execute(serviceProvider);

				TracingService.Trace("[RemoveSubscription] SubscriberId={0}, ProductId={1}", SubscriberId, ProductId);

				success = SubscriptionService.RemoveSubscription(SubscriberId, ProductId);

				message = success
					? $"Subscriber '{SubscriberId}' has been successfully removed from product '{ProductId}'."
					: $"No active subscription found for subscriber '{SubscriberId}' for product '{ProductId}'.";
			}
			catch (Exception ex)
			{
				message = $"Error removing subscriber: {ex.Message}";
				TracingService.Trace("[RemoveSubscription] Exception: {0}", ex);
			}
			finally
			{
				Context.OutputParameters["success"] = success;
				Context.OutputParameters["message"] = message;
				TracingService.Trace("[RemoveSubscription] Completed: success={0}, message={1}", success, message);
			}
		}
	}
}
