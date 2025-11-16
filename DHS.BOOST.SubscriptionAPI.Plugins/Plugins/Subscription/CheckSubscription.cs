using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Custom API plugin responsible for verifying whether a subscriber is associated with a given product.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The plugin expects a bound <c>boost_subscription</c> entity reference in the <c>Target</c> parameter
	/// and writes operation results to the following output parameters:
	/// </para>
	/// <list type="bullet">
	///   <item><c>isSubscribed</c> (Boolean): Indicates whether the subscriber is subscribed to the product.</item>
	///   <item><c>message</c> (String): Contains a descriptive message about the operation result.</item>
	/// </list>
	/// </remarks>
	public class CheckSubscription : SubscriptionPluginBase
	{
		public CheckSubscription(string jsonConfig = null)
			: base(jsonConfig) { }

		/// <summary>
		/// Executes the check operation to determine if a subscriber is currently subscribed to a product.
		/// </summary>
		public override void Execute(IServiceProvider serviceProvider)
		{	
			bool isSubscribed = false;
			string message = string.Empty;

			try
			{
				base.Execute(serviceProvider);

				TracingService.Trace("[CheckSubscription] SubscriberId={0}, ProductId={1}", SubscriberId, ProductId);

				isSubscribed = SubscriptionService.CheckSubscription(SubscriberId, ProductId);

				message = isSubscribed
					? $"Subscriber '{SubscriberId}' is subscribed to product '{ProductId}'."
					: $"Subscriber '{SubscriberId}' is not subscribed to product '{ProductId}'.";
			}
			catch (Exception ex)
			{
				message = $"Error checking subscription: {ex.Message}";
				TracingService.Trace("[CheckSubscription] Exception: {0}", ex);
			}
			finally
			{
				Context.OutputParameters["isSubscribed"] = isSubscribed;
				Context.OutputParameters["message"] = message;
				TracingService.Trace("[CheckSubscription] Completed: isSubscribed={0}, message={1}", isSubscribed, message);
			}
		}
	}
}
