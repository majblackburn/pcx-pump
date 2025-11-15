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
			var plugin = new RemoveProduct("{\"providerType\":\"mock\"}");
			var productServiceMock = new Mock<IProductService>();
			productServiceMock.Setup(p => p.RemoveProduct(It.IsAny<string>())).Returns(true);

			plugin.SetProductServiceForTest(productServiceMock.Object);

			ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(true, PluginContextMock.Object.OutputParameters["success"]);
		}

		[TestMethod]
		public void RemoveProduct_ServiceThrows_ErrorHandled()
		{
			var plugin = new RemoveProduct("{\"providerType\":\"mock\"}");
			var productServiceMock = new Mock<IProductService>();
			productServiceMock.Setup(p => p.RemoveProduct(It.IsAny<string>())).Throws(new Exception());

			plugin.SetProductServiceForTest(productServiceMock.Object);

			ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(false, PluginContextMock.Object.OutputParameters["success"]);
		}
	}
}
