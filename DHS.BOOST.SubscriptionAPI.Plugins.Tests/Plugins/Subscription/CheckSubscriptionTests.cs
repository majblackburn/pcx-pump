using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class CheckSubscriptionTests : SubscriptionPluginTestBase
	{
		[TestMethod]
		public void CheckSubscription_ShouldSetOutputParameters_WhenSubscribed()
		{
			// Arrange
			SetupUserSubscription();
			var plugin = new CheckSubscription(SubscriptionConfigJson);

			var subscriptionMock = new Mock<ISubscriptionService>();
			subscriptionMock.Setup(s => s.CheckSubscription("user@example.com", "topic123"))
							.Returns(true);
			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsTrue((bool)Context.Object.OutputParameters["isSubscribed"], "Expected isSubscribed = true");
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "is subscribed to product");
		}

		[TestMethod]
		public void CheckSubscription_ShouldSetOutputParameters_WhenNotSubscribed()
		{
			// Arrange
			SetupUserSubscription();
			var plugin = new CheckSubscription(SubscriptionConfigJson);

			var subscriptionMock = new Mock<ISubscriptionService>();
			subscriptionMock.Setup(s => s.CheckSubscription("user@example.com", "topic123"))
							.Returns(false);
			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsFalse((bool)Context.Object.OutputParameters["isSubscribed"], "Expected isSubscribed = false");
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "is not subscribed to product");
		}

		[TestMethod]
		public void CheckSubscription_ShouldCaptureException_WhenTargetMissing()
		{
			// Arrange
			var plugin = new CheckSubscription(SubscriptionConfigJson);

			Context.Object.InputParameters.Clear();
			Context.Object.OutputParameters.Clear();

			var subscriptionMock = new Mock<ISubscriptionService>();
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