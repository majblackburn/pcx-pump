using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class CheckSubscriberTests : SubscriptionPluginTestBase
	{
		[TestMethod]
		public void CheckSubscriber_ShouldSetOutputParameters_WhenSubscribed()
		{
			// Arrange
			SetupContactSubscription();
			var plugin = new CheckSubscriber(SubscriptionConfigJson);

			// Inject mock subscription service
			var subscriptionMock = new Mock<ISubscription>();
			subscriptionMock
				.Setup(s => s.CheckSubscriber("user@example.com", "topic123"))
				.Returns(true);

			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsTrue((bool)Context.Object.OutputParameters["isSubscribed"], "Expected isSubscribed = true");
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "is subscribed to topic");
		}

		[TestMethod]
		public void CheckSubscriber_ShouldSetOutputParameters_WhenNotSubscribed()
		{
			// Arrange
			SetupContactSubscription();
			var plugin = new CheckSubscriber(SubscriptionConfigJson);

			// Inject mock subscription service
			var subscriptionMock = new Mock<ISubscription>();
			subscriptionMock
				.Setup(s => s.CheckSubscriber("user@example.com", "topic123"))
				.Returns(false);

			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsFalse((bool)Context.Object.OutputParameters["isSubscribed"], "Expected isSubscribed = false");
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "is not subscribed to topic");
		}

		[TestMethod]
		public void CheckSubscriber_ShouldCaptureException_WhenTargetMissing()
		{
			// Arrange
			var plugin = new CheckSubscriber(SubscriptionConfigJson);

			// Simulate missing Target parameter
			Context.Object.InputParameters.Clear();
			Context.Object.OutputParameters.Clear();

			// Inject a dummy subscription service to avoid null reference
			var subscriptionMock = new Mock<ISubscription>();
			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsTrue(Context.Object.OutputParameters.Contains("isSubscribed"), "Output should include 'isSubscribed'.");
			Assert.IsTrue(Context.Object.OutputParameters.Contains("message"), "Output should include 'message'.");
			Assert.IsFalse((bool)Context.Object.OutputParameters["isSubscribed"], "Expected isSubscribed = false when missing Target.");
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "Bound Custom API requires 'Target'");
		}
	}
}
