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
			var plugin = new CheckSubscriber(null, null);

			SubscriptionService.Setup(s => s.CheckSubscriber("user@example.com", "topic123"))
							   .Returns(true);

			plugin.Execute(ServiceProvider.Object);

			Assert.IsTrue((bool)Context.Object.OutputParameters["isSubscribed"]);
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "is subscribed to topic");
		}

		[TestMethod]
		public void CheckSubscriber_ShouldSetOutputParameters_WhenNotSubscribed()
		{
			SetupContactSubscription();
			var plugin = new CheckSubscriber(null, null);

			SubscriptionService.Setup(s => s.CheckSubscriber("user@example.com", "topic123"))
							   .Returns(false);

			plugin.Execute(ServiceProvider.Object);

			Assert.IsFalse((bool)Context.Object.OutputParameters["isSubscribed"]);
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "is not subscribed to topic");
		}

		[TestMethod]
		public void CheckSubscriber_ShouldCaptureException_WhenTargetMissing()
		{
			var plugin = new CheckSubscriber(null, null);
			Context.SetupGet(c => c.InputParameters).Returns(new ParameterCollection());
			Context.SetupGet(c => c.OutputParameters).Returns(new ParameterCollection());

			plugin.Execute(ServiceProvider.Object);

			Assert.IsFalse((bool)Context.Object.OutputParameters["isSubscribed"]);
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "Bound Custom API requires 'Target'");
		}
	}
}
