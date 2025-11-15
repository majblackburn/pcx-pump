using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class AddSubscriptionTests : SubscriptionPluginTestBase
	{
		[TestMethod]
		public void AddSubscription_HappyPath_SetsSuccessTrue()
		{
			var plugin = new AddSubscription("{\"providerType\":\"mock\"}");
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				s => s.AddSubscription(It.IsAny<string>(), It.IsAny<string>()))
				.Returns(true);

			plugin.SetSubscriptionServiceForTest(subscriptionServiceMock.Object);

			var target = ArrangeSubscriptionEntity();
			ExecutePlugin(plugin);

			Assert.IsTrue((bool)PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "successfully");
		}

		[TestMethod]
		public void AddSubscription_ServiceThrows_ErrorHandled()
		{
			var plugin = new AddSubscription("{\"providerType\":\"mock\"}");
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(s => s.AddSubscription(It.IsAny<string>(), It.IsAny<string>()))
				.Throws(new Exception("boom"));

			plugin.SetSubscriptionServiceForTest(subscriptionServiceMock.Object);

			ArrangeSubscriptionEntity();
			ExecutePlugin(plugin);

			Assert.IsFalse((bool)PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "Error adding subscriber");
		}

		[TestMethod]
		public void AddSubscription_MissingTarget_WritesError()
		{
			var plugin = new AddSubscription("{\"providerType\":\"mock\"}");
			plugin.SetSubscriptionServiceForTest(new Mock<ISubscriptionService>().Object);

			// Do not set Target
			ExecutePlugin(plugin);

			Assert.IsFalse((bool)PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "requires 'Target'");
		}

		[TestMethod]
		public void AddSubscription_InvalidJsonConfig_Handled()
		{
			var plugin = new AddSubscription("{"); // invalid JSON

			ArrangeSubscriptionEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(false, PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "Invalid JSON");
		}

	}
}
