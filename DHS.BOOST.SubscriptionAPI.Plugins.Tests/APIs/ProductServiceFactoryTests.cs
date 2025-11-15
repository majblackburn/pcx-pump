using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class ProductServiceFactoryTests
	{
		private Mock<IOrganizationService> _orgServiceMock;

		[TestInitialize]
		public void Setup()
		{
			_orgServiceMock = new Mock<IOrganizationService>();
		}

		[TestMethod]
		public void Create_WithMockProvider_ReturnsMockProductService()
		{
			var factory = new ProductServiceFactory(_orgServiceMock.Object);
			var config = @"
			{
				""providerType"": ""mock""
			}";

			var svc = factory.Create(config);

			Assert.IsNotNull(svc);
			Assert.IsTrue(svc.GetType().FullName.Contains("MockProductService"));
		}

		[TestMethod]
		public void Create_WithGranicusProvider_ValidConfig_ReturnsGranicusService()
		{
			var factory = new ProductServiceFactory(_orgServiceMock.Object);
			var config = @"
			{
				""providerType"": ""granicus"",
				""apiUrl"": ""http://example.com"",
				""accountCode"": ""AC123"",
				""username"": ""sa123"",
				""password"": ""password123""
			}";

			var svc = factory.Create(config);

			Assert.IsNotNull(svc);
			Assert.IsTrue(svc.GetType().FullName.Contains("GranicusTopicService"));
		}

		[TestMethod]
		public void Create_GranicusProvider_MissingApiUrl_ThrowsArgumentException()
		{
			var factory = new ProductServiceFactory(_orgServiceMock.Object);
			var config = @"
			{
				""providerType"": ""granicus"",
				""accountCode"": ""AC123""
			}";

			var ex = Assert.ThrowsException<ArgumentException>(() => factory.Create(config));
			StringAssert.Contains(ex.Message, "ApiUrl");
		}

		[TestMethod]
		public void Create_GranicusProvider_MissingAccountCode_ThrowsArgumentException()
		{
			var factory = new ProductServiceFactory(_orgServiceMock.Object);
			var config = @"
			{
				""providerType"": ""granicus"",
				""apiUrl"": ""http://example.com""
			}";

			var ex = Assert.ThrowsException<ArgumentException>(() => factory.Create(config));
			StringAssert.Contains(ex.Message, "AccountCode");
		}

		[TestMethod]
		public void Create_InvalidJson_ThrowsArgumentException()
		{
			var factory = new ProductServiceFactory(_orgServiceMock.Object);
			var config = "{ this is not valid json }";

			Assert.ThrowsException<ArgumentException>(() => factory.Create(config));
		}

		[TestMethod]
		public void Create_EmptyProviderType_ThrowsArgumentException()
		{
			var factory = new ProductServiceFactory(_orgServiceMock.Object);
			var config = @"
			{
				""providerType"": """",
				""apiUrl"": ""http://example.com"",
				""accountCode"": ""AC123""
			}";

			var ex = Assert.ThrowsException<ArgumentException>(() => factory.Create(config));
			StringAssert.Contains(ex.Message, "ProviderType");
		}

		[TestMethod]
		public void Create_ExtraProperties_Ignored_StillCreatesService()
		{
			var factory = new ProductServiceFactory(_orgServiceMock.Object);
			var config = @"
			{
				""providerType"": ""mock"",
				""extraProp"": ""http://ignored.com""
			}";

			var svc = factory.Create(config);

			Assert.IsNotNull(svc);
			Assert.IsTrue(svc.GetType().FullName.Contains("MockProductService"));
		}
	}
}
