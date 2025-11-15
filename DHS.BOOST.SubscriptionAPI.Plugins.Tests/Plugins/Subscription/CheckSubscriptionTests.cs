using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class CheckSubscriptionTests : SubscriptionPluginTestBase
	{
		[TestMethod]
		public void CheckSubscription_WhenSubscribed_SetsIsSubscribedTrue()
		{
			var plugin = new CheckSubscription("{\"providerType\":\"mock\"}");
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				s => s.CheckSubscription(It.IsAny<string>(), It.IsAny<string>()))
				.Returns(true);

			plugin.SetSubscriptionServiceForTest(subscriptionServiceMock.Object);

			ArrangeSubscriptionEntity();
			ExecutePlugin(plugin);

			Assert.IsTrue((bool)PluginContextMock.Object.OutputParameters["isSubscribed"]);
		}

		[TestMethod]
		public void CheckSubscription_ServiceThrows_ErrorHandled()
		{
			var plugin = new CheckSubscription();
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				s => s.CheckSubscription(It.IsAny<string>(), It.IsAny<string>()))
				.Throws(new Exception("timeout"));

			plugin.SetSubscriptionServiceForTest(subscriptionServiceMock.Object);

			ArrangeSubscriptionEntity();
			ExecutePlugin(plugin);

			Assert.IsFalse((bool)PluginContextMock.Object.OutputParameters["isSubscribed"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "Error checking subscriber");
		}
	}
}
