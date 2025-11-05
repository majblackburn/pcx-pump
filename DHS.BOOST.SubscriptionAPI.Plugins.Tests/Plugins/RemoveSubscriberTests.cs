using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class RemoveSubscriberTests : SubscriptionPluginTestBase
	{
		[TestMethod]
		public void RemoveSubscriber_ShouldSetOutputParameters_OnSuccess()
		{
			// Arrange
			SetupContactSubscription();
			var plugin = new RemoveSubscriber(SubscriptionConfigJson);

			// Inject mock subscription service
			var subscriptionMock = new Mock<ISubscription>();
			subscriptionMock
				.Setup(s => s.RemoveSubscriber("user@example.com", "topic123"))
				.Returns(true);

			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsTrue((bool)Context.Object.OutputParameters["success"], "Expected success = true");
			StringAssert.Contains(
				(string)Context.Object.OutputParameters["message"],
				"has been successfully removed from topic");
		}

		[TestMethod]
		public void RemoveSubscriber_ShouldCaptureException_WhenTargetMissing()
		{
			// Arrange
			var plugin = new RemoveSubscriber(SubscriptionConfigJson);

			// Simulate missing Target
			Context.Object.InputParameters.Clear();
			Context.Object.OutputParameters.Clear();

			// Inject dummy subscription service to avoid null reference
			var subscriptionMock = new Mock<ISubscription>();
			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsTrue(Context.Object.OutputParameters.Contains("success"), "Output should include 'success'.");
			Assert.IsTrue(Context.Object.OutputParameters.Contains("message"), "Output should include 'message'.");
			Assert.IsFalse((bool)Context.Object.OutputParameters["success"], "Expected success = false when missing Target.");
			StringAssert.Contains(
				(string)Context.Object.OutputParameters["message"],
				"Bound Custom API requires 'Target'");
		}

		[TestMethod]
		public void RemoveSubscriber_ShouldSetOutputParameters_WhenNoActiveSubscription()
		{
			// Arrange
			SetupContactSubscription();
			var plugin = new RemoveSubscriber(SubscriptionConfigJson);

			// Inject mock subscription service that returns false
			var subscriptionMock = new Mock<ISubscription>();
			subscriptionMock
				.Setup(s => s.RemoveSubscriber("user@example.com", "topic123"))
				.Returns(false);

			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsFalse((bool)Context.Object.OutputParameters["success"], "Expected success = false if no active subscription.");
			StringAssert.Contains(
				(string)Context.Object.OutputParameters["message"],
				"No active subscription");
		}
	}
}
