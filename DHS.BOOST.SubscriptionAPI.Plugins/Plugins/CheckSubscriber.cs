using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	public class CheckSubscriber : SubscriptionBase
	{
		public CheckSubscriber(string unsecureConfig, string secureConfig)
			: base(unsecureConfig, secureConfig) { }

		public override void Execute(IServiceProvider serviceProvider)
		{	
			bool isSubscribed = false;
			string message = string.Empty;

			try
			{
				base.Execute(serviceProvider);

				TracingService.Trace("CheckSubscriber: SubscriberId={0}, TopicId={1}", SubscriberId, TopicId);
				isSubscribed = SubscriptionService.CheckSubscriber(
					SubscriberId,
					TopicId);

				message = isSubscribed 
							? $"Subscriber id: {SubscriberId} has a subscription to topic id: {TopicId}."
							: $"Subscriber id: {SubscriberId} doesn't have a subscription to topic id: {TopicId}.";
			}
			catch (Exception ex)
			{
				message = ex.Message;
				TracingService.Trace("Exception: {0}", ex);
			}
			finally
			{
				Context.OutputParameters["isSubscribed"] = isSubscribed;
				Context.OutputParameters["message"] = message;
				TracingService.Trace("isSubscribed={0}, message={1}", isSubscribed, message);
			}
		}
	}
}
