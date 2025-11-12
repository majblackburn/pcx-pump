using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class AddSubscriptionTests : SubscriptionPluginTestBase
	{
		[TestMethod]
		public void AddSubscription_ShouldSetOutputParameters_OnSuccess()
		{
			// Arrange
			SetupUserSubscription(); // sets Context.InputParameters["Target"] and OrgService mock data
			var plugin = new AddSubscription(SubscriptionConfigJson);

			// Inject mock subscription service
			var subscriptionMock = new Mock<ISubscriptionService>();
			subscriptionMock.Setup(s => s.AddSubscription("user@example.com", "topic123"))
							.Returns(true);
			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsTrue((bool)Context.Object.OutputParameters["success"], "Expected success = true");
			StringAssert.Contains(
				(string)Context.Object.OutputParameters["message"],
				"successfully added",
				"Message should indicate subscription was added successfully."
			);
		}

		[TestMethod]
		public void AddSubscription_ShouldCaptureException_WhenTargetMissing()
		{
			// Arrange
			var plugin = new AddSubscription(SubscriptionConfigJson);

			// Clear InputParameters to simulate missing Target
			Context.Object.InputParameters.Clear();
			Context.Object.OutputParameters.Clear();

			// Inject a dummy subscription service to avoid null reference
			var subscriptionMock = new Mock<ISubscriptionService>();
			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsTrue(Context.Object.OutputParameters.Contains("success"), "Expected 'success' output parameter.");
			Assert.IsTrue(Context.Object.OutputParameters.Contains("message"), "Expected 'message' output parameter.");

			Assert.IsFalse((bool)Context.Object.OutputParameters["success"], "Expected success = false for missing Target.");
			StringAssert.Contains(
				(string)Context.Object.OutputParameters["message"],
				"Bound Custom API requires 'Target'",
				"Expected message to indicate missing Target parameter."
			);
		}

		[TestMethod]
		public void AddSubscription_ShouldCaptureException_WhenSubscriptionFails()
		{
			// Arrange
			SetupUserSubscription();
			var plugin = new AddSubscription(SubscriptionConfigJson);

			// Inject mock subscription service that simulates a failure
			var subscriptionMock = new Mock<ISubscriptionService>();
			subscriptionMock.Setup(s => s.AddSubscription(It.IsAny<string>(), It.IsAny<string>()))
							.Returns(false);
			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsTrue(Context.Object.OutputParameters.Contains("success"), "Expected 'success' output parameter.");
			Assert.IsTrue(Context.Object.OutputParameters.Contains("message"), "Expected 'message' output parameter.");

			Assert.IsFalse((bool)Context.Object.OutputParameters["success"], "Expected success = false when provider fails.");

			var message = (string)Context.Object.OutputParameters["message"];
			Assert.IsTrue(
				message.Contains("Provider failed to add subscriber") ||
				message.Contains("Error adding subscriber"),
				$"Expected message to contain either 'Provider failed to add subscriber' or 'Error adding subscriber'. Actual: {message}"
			);
		}
	}
}
