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
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				s => s.RemoveSubscription(It.IsAny<string>(), It.IsAny<string>()))
				.Returns(true);

			var plugin = new RemoveSubscription(DefaultProvider);
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			ArrangeSubscriptionEntity();
			ExecutePlugin(plugin);

			Assert.IsTrue((bool)PluginContextMock.Object.OutputParameters["success"]);
		}

		[TestMethod]
		public void RemoveSubscription_ServiceThrows_ErrorHandled()
		{
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				s => s.RemoveSubscription(It.IsAny<string>(), It.IsAny<string>()))
				.Throws(new Exception("kaboom"));

			var plugin = new RemoveSubscription();
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			ArrangeSubscriptionEntity();
			ExecutePlugin(plugin);

			Assert.IsFalse((bool)PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "Error removing subscription");
		}
	}
}
