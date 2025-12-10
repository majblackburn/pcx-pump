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
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				p => p.AddProduct(It.IsAny<string>()))
				.Returns(true);

			var plugin = new AddProduct(DefaultProvider);
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			var targetRef = ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(true, PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], targetRef.Id.ToString());
		}

		[TestMethod]
		public void AddProduct_ProductServiceThrows_ErrorHandled()
		{
			var subscriptionServiceMock = new Mock<ISubscriptionService>();
			subscriptionServiceMock.Setup(
				p => p.AddProduct(It.IsAny<string>()))
				.Throws(new InvalidOperationException("boom"));

			var plugin = new AddProduct(DefaultProvider);
			plugin.SetServiceForTest(subscriptionServiceMock.Object);

			ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(false, PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "Error adding product");
		}

		[TestMethod]
		public void AddProduct_MissingTarget_WritesError()
		{
			var plugin = new AddProduct(DefaultProvider);
			plugin.SetServiceForTest(new Mock<ISubscriptionService>().Object);

			// Do not set InputParameters["Target"]
			ExecutePlugin(plugin);

			Assert.AreEqual(false, PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "requires 'Target'");
		}

		[TestMethod]
		public void AddProduct_InvalidJsonConfig_Handled()
		{
			var plugin = new AddProduct(InvalidJsonProvider);

			ArrangeProductEntity();
			ExecutePlugin(plugin);

			Assert.AreEqual(false, PluginContextMock.Object.OutputParameters["success"]);
			StringAssert.Contains((string)PluginContextMock.Object.OutputParameters["message"], "Invalid JSON");
		}
	}
}
