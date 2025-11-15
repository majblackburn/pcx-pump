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
			var plugin = new CheckProduct("{\"providerType\":\"mock\"}");
			var productServiceMock = new Mock<IProductService>();
			productServiceMock.Setup(p => p.CheckProduct(It.IsAny<string>())).Returns(true);

			plugin.SetProductServiceForTest(productServiceMock.Object);

			var targetRef = ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(true, PluginContextMock.Object.OutputParameters["doesExist"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "exists");
		}

		[TestMethod]
		public void CheckProduct_ServiceThrows_SetsErrorMessage()
		{
			var plugin = new CheckProduct("{\"providerType\":\"mock\"}");
			var productServiceMock = new Mock<IProductService>();
			productServiceMock.Setup(p => p.CheckProduct(It.IsAny<string>())).Throws(new TimeoutException());

			plugin.SetProductServiceForTest(productServiceMock.Object);

			ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(false, PluginContextMock.Object.OutputParameters["doesExist"]);
		}
	}
}