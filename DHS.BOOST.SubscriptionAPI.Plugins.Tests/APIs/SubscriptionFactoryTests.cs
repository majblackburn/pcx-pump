using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class SubscriptionFactoryTests
	{
		private Mock<IOrganizationService> _orgService;

		[TestInitialize]
		public void Setup()
		{
			_orgService = new Mock<IOrganizationService>();
		}

		[TestMethod]
		[ExpectedException(typeof(ArgumentException))]
		public void Create_ShouldThrow_WhenConfigIsNull()
		{
			// Arrange
			var factory = new SubscriptionServiceFactory(_orgService.Object);

			// Act
			factory.Create(null);
		}

		[TestMethod]
		[ExpectedException(typeof(ArgumentException))]
		public void Create_ShouldThrow_WhenConfigIsEmpty()
		{
			// Arrange
			var factory = new SubscriptionServiceFactory(_orgService.Object);

			// Act
			factory.Create(string.Empty);
		}

		[TestMethod]
		public void Create_ShouldReturnGranicusSubscription_WhenValidConfigProvided()
		{
			// Arrange
			string config = @"{
				""providerType"": ""Granicus"",
				""apiUrl"": ""https://api.example.com"",
				""apiKey"": ""secret-key""
			}";

			var factory = new SubscriptionServiceFactory(_orgService.Object);

			// Act
			var service = factory.Create(config);

			// Assert
			Assert.IsNotNull(service);
			Assert.IsInstanceOfType(service, typeof(Granicus.GranicusSubscriptionService));
		}

		[TestMethod]
		public void Create_ShouldReturnMockSubscription_WhenProviderIsUnknown()
		{
			// Arrange
			string config = @"{
				""providerType"": ""Mock"",
				""apiUrl"": ""https://somewhere.com"",
				""apiKey"": ""irrelevant""
			}";

			var factory = new SubscriptionServiceFactory(_orgService.Object);

			// Act
			var service = factory.Create(config);

			// Assert
			Assert.IsNotNull(service);
			Assert.IsInstanceOfType(service, typeof(Mock.MockSubscriptionService));
		}

		[TestMethod]
		[ExpectedException(typeof(ArgumentException))]
		public void Create_ShouldThrow_WhenJsonIsInvalid()
		{
			var factory = new SubscriptionServiceFactory(_orgService.Object);
			string json = @"{invalid json}";

			factory.Create(json);
		}

		[TestMethod]
		[ExpectedException(typeof(ArgumentException))]
		public void Create_ShouldThrow_WhenProviderTypeMissing()
		{
			var factory = new SubscriptionServiceFactory(_orgService.Object);
			string json = @"{""apiUrl"":""https://example.com"",""apiKey"":""secret""}";

			factory.Create(json);
		}

		[TestMethod]
		[ExpectedException(typeof(ArgumentException))]
		public void Create_ShouldThrow_WhenGranicusApiUrlMissing()
		{
			// Arrange
			string config = @"{
				""providerType"": ""Granicus"",
				""apiKey"": ""secret-key""
			}";

			var factory = new SubscriptionServiceFactory(_orgService.Object);

			// Act
			factory.Create(config);
		}

		[TestMethod]
		[ExpectedException(typeof(ArgumentException))]
		public void Create_ShouldThrow_WhenGranicusApiKeyMissing()
		{
			// Arrange
			string config = @"{
				""providerType"": ""Granicus"",
				""apiUrl"": ""https://api.example.com""
			}";

			var factory = new SubscriptionServiceFactory(_orgService.Object);

			// Act
			factory.Create(config);
		}
	}
}
