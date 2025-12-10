using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class RemoveSubscriberTests : SubscriberPluginTestBase
	{
		[TestMethod]
		public void RemoveSubscriber_HappyPath_SetsSuccessTrue()
		{
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				s => s.RemoveSubscriber(It.IsAny<string>()))
				.Returns(true);

			var plugin = new RemoveSubscriber(DefaultProvider);
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			ArrangeSubscriberEntity();
			ExecutePlugin(plugin);

			Assert.IsTrue((bool)PluginContextMock.Object.OutputParameters["success"]);
		}

		[TestMethod]
		public void RemoveSubscriber_ServiceThrows_ErrorHandled()
		{
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				s => s.RemoveSubscriber(It.IsAny<string>()))
				.Throws(new Exception("kaboom"));

			var plugin = new RemoveSubscriber();
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			ArrangeSubscriberEntity();
			ExecutePlugin(plugin);

			Assert.IsFalse((bool)PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "Error removing subscriber");
		}
	}
}
