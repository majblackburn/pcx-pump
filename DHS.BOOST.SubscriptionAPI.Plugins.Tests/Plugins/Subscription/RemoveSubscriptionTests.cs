using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class RemoveSubscriptionTests : SubscriptionPluginTestBase
	{
		[TestMethod]
		public void RemoveSubscription_HappyPath_SetsSuccessTrue()
		{
			var plugin = new RemoveSubscription("{\"providerType\":\"mock\"}");
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				s => s.RemoveSubscription(It.IsAny<string>(), It.IsAny<string>()))
				.Returns(true);

			plugin.SetSubscriptionServiceForTest(subscriptionServiceMock.Object);

			ArrangeSubscriptionEntity();
			ExecutePlugin(plugin);

			Assert.IsTrue((bool)PluginContextMock.Object.OutputParameters["success"]);
		}

		[TestMethod]
		public void RemoveSubscription_ServiceThrows_ErrorHandled()
		{
			var plugin = new RemoveSubscription();
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				s => s.RemoveSubscription(It.IsAny<string>(), It.IsAny<string>()))
				.Throws(new Exception("kaboom"));

			plugin.SetSubscriptionServiceForTest(subscriptionServiceMock.Object);

			ArrangeSubscriptionEntity();
			ExecutePlugin(plugin);

			Assert.IsFalse((bool)PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "Error removing subscriber");
		}
	}
}
