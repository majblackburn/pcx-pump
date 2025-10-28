using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class AddSubscriberTests : SubscriptionPluginTestBase
	{
		[TestMethod]
		public void AddSubscriber_ShouldSetOutputParameters_OnSuccess()
		{
			// Arrange
			SetupContactSubscription();
			var plugin = new AddSubscriber(SUBSCRIPTION_PROVIDER, null);

			SubscriptionService.Setup(s => s.AddSubscriber("user@example.com", "topic123"))
							   .Returns(true);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsTrue((bool)Context.Object.OutputParameters["success"]);
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "Added subscriber id");
		}

		[TestMethod]
		public void AddSubscriber_ShouldCaptureException_WhenTargetMissing()
		{
			// Arrange
			var plugin = new AddSubscriber(SUBSCRIPTION_PROVIDER, null);
			Context.SetupGet(c => c.InputParameters).Returns(new ParameterCollection()); // Missing Target
			Context.SetupGet(c => c.OutputParameters).Returns(new ParameterCollection());

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsFalse((bool)Context.Object.OutputParameters["success"]);
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "Bound Custom API requires 'Target'");
		}
	}
}
