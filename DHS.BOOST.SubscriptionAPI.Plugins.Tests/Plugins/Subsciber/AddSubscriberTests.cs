using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class AddSubscriberTests : SubscriberPluginTestBase
	{
		[TestMethod]
		public void AddSubscriber_HappyPath_SetsSuccessTrue()
		{
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				s => s.AddSubscriber(It.IsAny<string>()))
				.Returns(true);

			var plugin = new AddSubscriber(DefaultProvider);
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			var target = ArrangeSubscriberEntity();
			ExecutePlugin(plugin);

			Assert.IsTrue((bool)PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "successfully");
		}

		[TestMethod]
		public void AddSubscriber_ServiceThrows_ErrorHandled()
		{
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				s => s.AddSubscriber(It.IsAny<string>()))
				.Throws(new Exception("boom"));

			var plugin = new AddSubscriber(DefaultProvider);
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			ArrangeSubscriberEntity();
			ExecutePlugin(plugin);

			Assert.IsFalse((bool)PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "Error adding subscriber");
		}

		[TestMethod]
		public void AddSubscriber_MissingTarget_WritesError()
		{
			var plugin = new AddSubscriber(DefaultProvider);
			plugin.SetServiceForTest(new Mock<ISubscriptionService>().Object);

			// Do not set Target
			ExecutePlugin(plugin);

			Assert.IsFalse((bool)PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "requires 'Target'");
		}

		[TestMethod]
		public void AddSubscriber_InvalidJsonConfig_Handled()
		{
			var plugin = new AddSubscriber(InvalidJsonProvider);

			ArrangeSubscriberEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(false, PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "Invalid JSON");
		}

	}
}
