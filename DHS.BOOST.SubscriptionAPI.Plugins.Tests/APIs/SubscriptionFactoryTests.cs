using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class SubscriptionFactoryTests
	{
		private const string ProviderVar = "boost_SUBSCRIPTION_PROVIDER";
		private const string ApiUrlVar = "boost_GRANICUS_API_URL";
		private const string ApiKeyVar = "boost_GRANICUS_API_Key";

		private string _originalProvider;
		private string _originalApiUrl;
		private string _originalApiKey;

		[TestInitialize]
		public void TestInitialize()
		{
			_originalProvider = Environment.GetEnvironmentVariable(ProviderVar);
			_originalApiUrl = Environment.GetEnvironmentVariable(ApiUrlVar);
			_originalApiKey = Environment.GetEnvironmentVariable(ApiKeyVar);

			// Clear values for isolation
			Environment.SetEnvironmentVariable(ProviderVar, null);
			Environment.SetEnvironmentVariable(ApiUrlVar, null);
			Environment.SetEnvironmentVariable(ApiKeyVar, null);
		}

		[TestCleanup]
		public void TestCleanup()
		{
			Environment.SetEnvironmentVariable(ProviderVar, _originalProvider);
			Environment.SetEnvironmentVariable(ApiUrlVar, _originalApiUrl);
			Environment.SetEnvironmentVariable(ApiKeyVar, _originalApiKey);
		}

		[TestMethod]
		public void Create_ShouldReturnMock_WhenConfigIsNullOrEmpty()
		{
			// Arrange — Set temporary test environment values
			Environment.SetEnvironmentVariable(ProviderVar, "mock");
			Environment.SetEnvironmentVariable(ApiUrlVar, "");
			Environment.SetEnvironmentVariable(ApiKeyVar, "");
			
			// Act
			var svc1 = SubscriptionFactory.Create(null);
			var svc2 = SubscriptionFactory.Create(string.Empty);

			// Assert
			Assert.IsNotNull(svc1, "Service should not be null when config is null.");
			Assert.IsNotNull(svc2, "Service should not be null when config is empty.");

			Assert.IsInstanceOfType(svc1, typeof(MockSubscription), "Expected MockSubscription for null config.");
			Assert.IsInstanceOfType(svc2, typeof(MockSubscription), "Expected MockSubscription for empty config.");
		}

		[TestMethod]
		public void Create_ShouldReturnMock_WhenProviderIsMock()
		{
			var config = $"{ProviderVar}=mock";
			var svc = SubscriptionFactory.Create(config);

			Assert.IsNotNull(svc);
			Assert.IsInstanceOfType(svc, typeof(MockSubscription));
		}

		[TestMethod]
		public void Create_ShouldReturnGranicus_WhenValidConfigProvided()
		{
			var config = $"{ProviderVar}=granicus;{ApiUrlVar}=https://api.example.com;{ApiKeyVar}=secret";
			var svc = SubscriptionFactory.Create(config);

			Assert.IsNotNull(svc);
			Assert.IsInstanceOfType(svc, typeof(GranicusSubscription));
		}

		[TestMethod]
		public void Create_ShouldThrow_WhenGranicusApiUrlMissing()
		{
			var config = $"{ProviderVar}=granicus;{ApiKeyVar}=secret";
			try
			{
				SubscriptionFactory.Create(config);
				Assert.Fail("Expected an exception due to missing API URL.");
			}
			catch (ArgumentException ex)
			{
				StringAssert.Contains(ex.Message, ApiUrlVar, "Missing API URL message mismatch.");
			}
		}

		[TestMethod]
		public void Create_ShouldThrow_WhenGranicusApiKeyMissing()
		{
			var config = $"{ProviderVar}=granicus;{ApiUrlVar}=https://api.example.com";
			try
			{
				SubscriptionFactory.Create(config);
				Assert.Fail("Expected an exception due to missing API key.");
			}
			catch (ArgumentException ex)
			{
				StringAssert.Contains(ex.Message, ApiKeyVar, "Missing API Key message mismatch.");
			}
		}

		[TestMethod]
		public void Create_ShouldUseEnvironmentVariables_WhenConfigIsMissing()
		{
			Environment.SetEnvironmentVariable(ProviderVar, "granicus");
			Environment.SetEnvironmentVariable(ApiUrlVar, "https://env.example.com");
			Environment.SetEnvironmentVariable(ApiKeyVar, "env-secret");

			var svc = SubscriptionFactory.Create(null);
			Assert.IsNotNull(svc);
			Assert.IsInstanceOfType(svc, typeof(GranicusSubscription));
		}
	}
}
