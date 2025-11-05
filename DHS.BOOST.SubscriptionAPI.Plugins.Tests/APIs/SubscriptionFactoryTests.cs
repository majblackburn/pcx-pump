using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Moq;
using System;
using System.Collections.Generic;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	[TestClass]
	public class SubscriptionFactoryTests
	{
		private const string ProviderVar = "boost_SUBSCRIPTION_PROVIDER";
		private const string ApiUrlVar = "boost_GRANICUS_API_URL";
		private const string ApiKeyVar = "boost_GRANICUS_API_Key";

		protected Mock<IOrganizationService> OrgService;
		protected List<Entity> SeededEntities;

		[TestInitialize]
		public void TestInitialize()
		{
			OrgService = new Mock<IOrganizationService>();
			SeededEntities = new List<Entity>();
		}

		[TestMethod]
		public void Create_ShouldReturnMock_WhenConfigIsNullOrEmpty()
		{
			// Arrange — Set temporary test environment values
			ClearSeededEnvironmentVariables();
			SeedEnvironmentVariable(ProviderVar, "mock");
			SeedEnvironmentVariable(ApiUrlVar, "");
			SeedEnvironmentVariable(ApiKeyVar, "");

			// Act
			var factory = new SubscriptionFactory(OrgService.Object);
			var svc1 = factory.Create(null);
			var svc2 = factory.Create(string.Empty);

			// Assert
			Assert.IsNotNull(svc1, "Service should not be null when config is null.");
			Assert.IsNotNull(svc2, "Service should not be null when config is empty.");

			Assert.IsInstanceOfType(svc1, typeof(MockSubscription), "Expected MockSubscription for null config.");
			Assert.IsInstanceOfType(svc2, typeof(MockSubscription), "Expected MockSubscription for empty config.");
		}

		[TestMethod]
		public void Create_ShouldReturnMock_WhenProviderIsMock()
		{
			ClearSeededEnvironmentVariables();

			var config = $"{ProviderVar}=mock";
			var factory = new SubscriptionFactory(OrgService.Object);
			var svc = factory.Create(config);

			Assert.IsNotNull(svc);
			Assert.IsInstanceOfType(svc, typeof(MockSubscription));
		}

		[TestMethod]
		public void Create_ShouldReturnGranicus_WhenValidConfigProvided()
		{
			ClearSeededEnvironmentVariables();

			var config = $"{ProviderVar}=granicus;{ApiUrlVar}=https://api.example.com;{ApiKeyVar}=secret";
			var factory = new SubscriptionFactory(OrgService.Object);
			var svc = factory.Create(config);

			Assert.IsNotNull(svc);
			Assert.IsInstanceOfType(svc, typeof(GranicusSubscription));
		}

		[TestMethod]
		public void Create_ShouldThrow_WhenGranicusApiUrlMissing()
		{
			ClearSeededEnvironmentVariables();

			var config = $"{ProviderVar}=granicus;{ApiKeyVar}=secret";
			try
			{
				var factory = new SubscriptionFactory(OrgService.Object);
				var svc = factory.Create(config);
				Assert.Fail("Expected an exception due to missing API URL.");
			}
			catch (ArgumentException ex)
			{
				StringAssert.Contains(ex.Message, ApiUrlVar, "is required.");
			}
		}

		[TestMethod]
		public void Create_ShouldThrow_WhenGranicusApiKeyMissing()
		{
			ClearSeededEnvironmentVariables();

			var config = $"{ProviderVar}=granicus;{ApiUrlVar}=https://api.example.com";
			try
			{
				var factory = new SubscriptionFactory(OrgService.Object);
				var svc = factory.Create(config);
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
			ClearSeededEnvironmentVariables();

			SeedEnvironmentVariable(ProviderVar, "granicus");
			SeedEnvironmentVariable(ApiUrlVar, "https://env.example.com");
			SeedEnvironmentVariable(ApiKeyVar, "env-secret");

			var factory = new SubscriptionFactory(OrgService.Object);
			var svc = factory.Create(null);
			Assert.IsNotNull(svc);
			Assert.IsInstanceOfType(svc, typeof(GranicusSubscription));
		}


		/// <summary>
		/// Helper to seed environment variable definition + runtime value.
		/// </summary>
		private void SeedEnvironmentVariable(
			string schemaName,
			string runtimeValue = null,
			string defaultValue = null)
		{
			var entity = new Entity("environmentvariabledefinition")
			{
				Id = Guid.NewGuid()
			};

			if (!string.IsNullOrEmpty(defaultValue))
				entity["defaultvalue"] = defaultValue;

			if (!string.IsNullOrEmpty(runtimeValue))
			{
				// Create linked runtime value
				var aliasedValue = new AliasedValue("environmentvariablevalue", "value", runtimeValue);
				entity["value.value"] = aliasedValue;
			}

			SeededEntities.Add(entity);

			// Setup RetrieveMultiple to return current seeded entities
			OrgService
				.Setup(s => s.RetrieveMultiple(It.IsAny<QueryExpression>()))
				.Returns(() =>
				{
					var collection = new EntityCollection();
					collection.Entities.AddRange(SeededEntities);
					return collection;
				});
		}

		/// <summary>
		/// Clears all seeded environment variables.
		/// </summary>
		private void ClearSeededEnvironmentVariables()
		{
			SeededEntities.Clear();
		}
	}
}
