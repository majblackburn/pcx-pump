using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class AddProductTests : ProductPluginTestBase
	{
		[TestMethod]
		public void AddProduct_HappyPath_SetsSuccessTrue()
		{
			var plugin = new AddProduct("{\"providerType\":\"mock\"}");
			var productServiceMock = new Mock<IProductService>();
			productServiceMock.Setup(p => p.AddProduct(It.IsAny<string>())).Returns(true);

			plugin.SetProductServiceForTest(productServiceMock.Object);

			var targetRef = ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(true, PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], targetRef.Id.ToString());
		}

		[TestMethod]
		public void AddProduct_ProductServiceThrows_ErrorHandled()
		{
			var plugin = new AddProduct("{\"providerType\":\"mock\"}");
			var productServiceMock = new Mock<IProductService>();
			productServiceMock.Setup(p => p.AddProduct(It.IsAny<string>())).Throws(new InvalidOperationException("boom"));

			plugin.SetProductServiceForTest(productServiceMock.Object);

			ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(false, PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "Error adding product");
		}

		[TestMethod]
		public void AddProduct_MissingTarget_WritesError()
		{
			var plugin = new AddProduct("{\"providerType\":\"mock\"}");
			plugin.SetProductServiceForTest(new Mock<IProductService>().Object);

			// Do not set InputParameters["Target"]
			ExecutePlugin(plugin);

			Assert.AreEqual(false, PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "requires 'Target'");
		}

		[TestMethod]
		public void AddProduct_InvalidJsonConfig_Handled()
		{
			var plugin = new AddProduct("{"); // invalid JSON

			ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(false, PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "Invalid JSON");
		}
	}
}
