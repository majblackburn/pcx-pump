using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class RemoveSubscriptionTests : SubscriptionPluginTestBase
	{
		[TestMethod]
		public void RemoveSubscription_ShouldSetOutputParameters_OnSuccess()
		{
			// Arrange
			SetupUserSubscription();
			var plugin = new RemoveSubscription(SubscriptionConfigJson);

			var subscriptionMock = new Mock<ISubscriptionService>();
			subscriptionMock.Setup(s => s.RemoveSubscription("user@example.com", "topic123"))
							.Returns(true);
			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsTrue((bool)Context.Object.OutputParameters["success"], "Expected success = true");
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "has been successfully removed from product");
		}

		[TestMethod]
		public void RemoveSubscription_ShouldCaptureException_WhenTargetMissing()
		{
			// Arrange
			var plugin = new RemoveSubscription(SubscriptionConfigJson);

			Context.Object.InputParameters.Clear();
			Context.Object.OutputParameters.Clear();

			var subscriptionMock = new Mock<ISubscriptionService>();
			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsTrue(Context.Object.OutputParameters.Contains("success"), "Output should include 'success'.");
			Assert.IsTrue(Context.Object.OutputParameters.Contains("message"), "Output should include 'message'.");
			Assert.IsFalse((bool)Context.Object.OutputParameters["success"], "Expected success = false when missing Target.");
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "Bound Custom API requires 'Target'");
		}

		[TestMethod]
		public void RemoveSubscription_ShouldSetOutputParameters_WhenNoActiveSubscription()
		{
			// Arrange
			SetupUserSubscription();
			var plugin = new RemoveSubscription(SubscriptionConfigJson);

			var subscriptionMock = new Mock<ISubscriptionService>();
			subscriptionMock.Setup(s => s.RemoveSubscription("user@example.com", "topic123"))
							.Returns(false);
			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsFalse((bool)Context.Object.OutputParameters["success"], "Expected success = false if no active subscription.");
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "No active subscription");
		}
	}
}
