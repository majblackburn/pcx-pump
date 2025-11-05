using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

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
			var plugin = new AddSubscriber(SubscriptionConfigJson);

			// Inject mock subscription service
			var subscriptionMock = new Mock<ISubscription>();
			subscriptionMock.Setup(s => s.AddSubscriber("user@example.com", "topic123")).Returns(true);
			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsTrue((bool)Context.Object.OutputParameters["success"], "Expected success = true");
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "successfully added");
		}

		[TestMethod]
		public void AddSubscriber_ShouldCaptureException_WhenTargetMissing()
		{
			// Arrange
			var plugin = new AddSubscriber(SubscriptionConfigJson);

			// Missing 'Target' parameter simulates invalid CRM call
			Context.Object.InputParameters.Clear();

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsFalse((bool)Context.Object.OutputParameters["success"], "Expected success = false");
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "Bound Custom API requires 'Target'");
		}

		[TestMethod]
		public void AddSubscriber_ShouldCaptureException_WhenSubscriptionFails()
		{
			// Arrange
			SetupContactSubscription();
			var plugin = new AddSubscriber(SubscriptionConfigJson);

			// Inject mock subscription service that returns false
			var subscriptionMock = new Mock<ISubscription>();
			subscriptionMock.Setup(s => s.AddSubscriber(It.IsAny<string>(), It.IsAny<string>()))
							.Returns(false);
			plugin.SetSubscriptionServiceForTest(subscriptionMock.Object);

			// Act
			plugin.Execute(ServiceProvider.Object);

			// Assert
			Assert.IsFalse((bool)Context.Object.OutputParameters["success"], "Expected success = false when provider fails");
			StringAssert.Contains((string)Context.Object.OutputParameters["message"], "Provider failed to add subscriber");
		}
	}
}
