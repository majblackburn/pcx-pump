using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class CheckProductTests : ProductPluginTestBase
	{
		[TestMethod]
		public void CheckProduct_WhenExists_SetsDoesExistTrue()
		{
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				p => p.CheckProduct(It.IsAny<string>()))
				.Returns(true);

			var plugin = new CheckProduct(DefaultProvider);
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			var targetRef = ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(true, PluginContextMock.Object.OutputParameters["doesExist"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "exists");
		}

		[TestMethod]
		public void CheckProduct_ServiceThrows_SetsErrorMessage()
		{
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				p => p.CheckProduct(It.IsAny<string>()))
				.Throws(new TimeoutException());

			var plugin = new CheckProduct(DefaultProvider);
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(false, PluginContextMock.Object.OutputParameters["doesExist"]);
		}
	}
}