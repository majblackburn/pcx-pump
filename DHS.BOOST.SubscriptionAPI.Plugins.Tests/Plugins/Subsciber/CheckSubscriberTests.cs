using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class CheckSubscriberTests : SubscriberPluginTestBase
	{
		[TestMethod]
		public void CheckSubscriber_WhenExistTrue()
		{
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				s => s.CheckSubscriber(It.IsAny<string>()))
				.Returns(true);

			var plugin = new CheckSubscriber(DefaultProvider);
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			ArrangeSubscriberEntity();
			ExecutePlugin(plugin);

			Assert.IsTrue((bool)PluginContextMock.Object.OutputParameters["isInSystem"]);
		}

		[TestMethod]
		public void CheckSubscriber_ServiceThrows_ErrorHandled()
		{
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				s => s.CheckSubscriber(It.IsAny<string>()))
				.Throws(new Exception("timeout"));

			var plugin = new CheckSubscriber();
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			ArrangeSubscriberEntity();
			ExecutePlugin(plugin);

			Assert.IsFalse((bool)PluginContextMock.Object.OutputParameters["isInSystem"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "Error checking subscriber");
		}
	}
}
