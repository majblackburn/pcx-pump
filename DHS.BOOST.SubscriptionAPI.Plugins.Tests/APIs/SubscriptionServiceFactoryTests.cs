using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class SubscriptionServiceFactoryTests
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
			var factory = new SubscriptionServiceFactory(_orgService.Object);

			factory.Create(null);
		}

		[TestMethod]
		[ExpectedException(typeof(ArgumentException))]
		public void Create_ShouldThrow_WhenConfigIsEmpty()
		{
			var factory = new SubscriptionServiceFactory(_orgService.Object);

			factory.Create(string.Empty);
		}

		[TestMethod]
		public void Create_ShouldReturnGranicusSubscription_WhenValidConfigProvided()
		{
			var config = @"
			{
				""providerType"": ""granicus"",
				""apiUrl"": ""http://example.com"",
				""accountCode"": ""AC123"",
				""username"": ""sa123"",
				""password"": ""password123""
			}";

			var factory = new SubscriptionServiceFactory(_orgService.Object);

			var service = factory.Create(config);

			Assert.IsNotNull(service);
			Assert.IsInstanceOfType(service, typeof(Granicus.GranicusSubscriptionService));
		}

		[TestMethod]
		public void Create_ShouldReturnMockSubscription_WhenProviderIsUnknown()
		{
			var config = @"
			{
				""providerType"": ""unknown""
			}";

			var factory = new SubscriptionServiceFactory(_orgService.Object);

			var service = factory.Create(config);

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
			var config = @"
			{
				//""providerType"": ""granicus"",
				""apiUrl"": ""http://example.com"",
				""accountCode"": ""AC123"",
				""username"": ""sa123"",
				""password"": ""password123""
			}";

			factory.Create(config);
		}

		[TestMethod]
		[ExpectedException(typeof(ArgumentException))]
		public void Create_ShouldThrow_WhenGranicusApiUrlMissing()
		{
			var config = @"
			{
				""providerType"": ""granicus"", 
				//""apiUrl"": ""http://example.com"",
				""accountCode"": ""AC123"",
				""username"": ""sa123"",
				""password"": ""password123""
			}";

			var factory = new SubscriptionServiceFactory(_orgService.Object);

			factory.Create(config);
		}

		[TestMethod]
		[ExpectedException(typeof(ArgumentException))]
		public void Create_ShouldThrow_WhenGranicusAccountCodeMissing()
		{
			var config = @"
			{
				""providerType"": ""granicus"", 
				""apiUrl"": ""http://example.com"",
				//""accountCode"": ""AC123"",
				""username"": ""sa123"",
				""password"": ""password123""
			}";

			var factory = new SubscriptionServiceFactory(_orgService.Object);

			factory.Create(config);
		}
	}
}
