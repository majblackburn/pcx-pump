using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class RemoveSubscriberTests : SubscriptionPluginTestBase
	{
		[TestMethod]
		public void RemoveSubscriber_ShouldSetOutputParameters_OnSuccess()
		{
			// Arrange
			SetupContactSubscription(); // sets SubscriberId = user@example.com, TopicId = topic123
			var plugin = new RemoveSubscriber(SUBSCRIPTION_PROVIDER, null);

			SubscriptionService.Setup(s => s.RemoveSubscriber("user@example.com", "topic123"))
							   .Returns(true);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsTrue((bool)Context.Object.OutputParameters["success"]);
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "Removed subscriber id");
		}

		[TestMethod]
		public void RemoveSubscriber_ShouldCaptureException_WhenTargetMissing()
		{
			// Arrange
			var plugin = new RemoveSubscriber(SUBSCRIPTION_PROVIDER, null);

			Context.SetupGet(c => c.InputParameters).Returns(new ParameterCollection()); // No Target
			Context.SetupGet(c => c.OutputParameters).Returns(new ParameterCollection());

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsFalse((bool)Context.Object.OutputParameters["success"]);
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "Bound Custom API requires 'Target'");
		}
	}
}
