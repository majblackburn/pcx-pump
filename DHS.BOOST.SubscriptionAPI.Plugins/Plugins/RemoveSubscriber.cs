using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	public class RemoveSubscriber : SubscriptionBase
	{
		public RemoveSubscriber(string unsecureConfig, string secureConfig)
			: base(unsecureConfig, secureConfig) { }

		public override void Execute(IServiceProvider serviceProvider)
		{
			bool success = false;
			string message = string.Empty;

			try
			{
				base.Execute(serviceProvider);

				TracingService.Trace("RemoveSubscriber: SubscriberId={0}, TopicId={1}", SubscriberId, TopicId);
				success = SubscriptionService.RemoveSubscriber(
					SubscriberId,
					TopicId);

				message = $"Subscriber '{SubscriberId}' has been successfully removed from topic '{TopicId}'.";
			}
			catch (Exception ex)
			{
				message = ex.Message;
				TracingService.Trace("Exception: {0}", ex);
			}
			finally
			{
				Context.OutputParameters["success"] = success;
				Context.OutputParameters["message"] = message;
				TracingService.Trace("success={0}, message={1}", success, message);
			}
		}
	}
}
