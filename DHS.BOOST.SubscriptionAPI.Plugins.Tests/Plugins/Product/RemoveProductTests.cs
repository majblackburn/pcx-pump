using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class RemoveProductTests : ProductPluginTestBase
	{
		[TestMethod]
		public void RemoveProduct_HappyPath_SetsSuccessTrue()
		{
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				p => p.RemoveProduct(It.IsAny<string>()))
				.Returns(true);

			var plugin = new RemoveProduct(DefaultProvider);
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(true, PluginContextMock.Object.OutputParameters["success"]);
		}

		[TestMethod]
		public void RemoveProduct_ServiceThrows_ErrorHandled()
		{
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				p => p.RemoveProduct(It.IsAny<string>()))
				.Throws(new Exception());

			var plugin = new RemoveProduct(DefaultProvider);
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(false, PluginContextMock.Object.OutputParameters["success"]);
		}
	}
}
