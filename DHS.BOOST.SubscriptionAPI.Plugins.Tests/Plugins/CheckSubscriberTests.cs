using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class CheckSubscriberTests : SubscriptionPluginTestBase
	{
		[TestMethod]
		public void CheckSubscriber_ShouldSetOutputParameters_WhenSubscribed()
		{
			SetupContactSubscription();
			var plugin = new CheckSubscriber(SUBSCRIPTION_PROVIDER, null);

			SubscriptionService.Setup(s => s.CheckSubscriber("user@example.com", "topic123"))
							   .Returns(true);

			plugin.Execute(ServiceProvider.Object);

			Assert.IsTrue((bool)Context.Object.OutputParameters["isSubscribed"]);
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "has a subscription");
		}

		[TestMethod]
		public void CheckSubscriber_ShouldSetOutputParameters_WhenNotSubscribed()
		{
			SetupContactSubscription();
			var plugin = new CheckSubscriber(SUBSCRIPTION_PROVIDER, null);

			SubscriptionService.Setup(s => s.CheckSubscriber("user@example.com", "topic123"))
							   .Returns(false);

			plugin.Execute(ServiceProvider.Object);

			Assert.IsTrue((bool)Context.Object.OutputParameters["isSubscribed"]);
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "has a subscription");
		}

		[TestMethod]
		public void CheckSubscriber_ShouldCaptureException_WhenTargetMissing()
		{
			var plugin = new CheckSubscriber(SUBSCRIPTION_PROVIDER, null);
			Context.SetupGet(c => c.InputParameters).Returns(new ParameterCollection());
			Context.SetupGet(c => c.OutputParameters).Returns(new ParameterCollection());

			plugin.Execute(ServiceProvider.Object);

			Assert.IsFalse((bool)Context.Object.OutputParameters["isSubscribed"]);
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "Bound Custom API requires 'Target'");
		}
	}
}
