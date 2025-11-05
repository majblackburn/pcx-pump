using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	public abstract class SubscriptionPluginTestBase
	{
		//protected const string SUBSCRIPTION_PROVIDER = "mock";

		protected Mock<IServiceProvider> ServiceProvider;
		protected Mock<IPluginExecutionContext> Context;
		protected Mock<ITracingService> Tracing;
		protected Mock<IOrganizationServiceFactory> ServiceFactory;
		protected Mock<IOrganizationService> OrgService;
		protected Mock<ISubscription> SubscriptionService;

		[TestInitialize]
		public void BaseInitialize()
		{
			ServiceProvider = new Mock<IServiceProvider>();
			Context = new Mock<IPluginExecutionContext>();
			Tracing = new Mock<ITracingService>();
			ServiceFactory = new Mock<IOrganizationServiceFactory>();
			OrgService = new Mock<IOrganizationService>();
			SubscriptionService = new Mock<ISubscription>();

			ServiceProvider.Setup(s => s.GetService(typeof(IPluginExecutionContext)))
						   .Returns(Context.Object);
			ServiceProvider.Setup(s => s.GetService(typeof(ITracingService)))
						   .Returns(Tracing.Object);
			ServiceProvider.Setup(s => s.GetService(typeof(IOrganizationServiceFactory)))
						   .Returns(ServiceFactory.Object);
			ServiceFactory.Setup(f => f.CreateOrganizationService(It.IsAny<Guid>()))
						  .Returns(OrgService.Object);

			SubscriptionFactoryTest.SetTestInstance(SubscriptionService.Object);
		}

		[TestCleanup]
		public void BaseCleanup()
		{
			SubscriptionFactoryTest.SetTestInstance(null);
		}

		/// <summary>
		/// Helper to mock subscription and contact retrieval for a simple "contact" customer
		/// </summary>
		protected void SetupContactSubscription(string email = "user@example.com", string topicId = "topic123")
		{
			var targetRef = new EntityReference("boost_subscription", Guid.NewGuid());
			Context.SetupGet(c => c.InputParameters)
				   .Returns(new ParameterCollection { { "Target", targetRef } });
			Context.SetupGet(c => c.OutputParameters)
				   .Returns(new ParameterCollection());
			Context.SetupGet(c => c.UserId).Returns(Guid.NewGuid());

			// Subscription record
			var subscription = new Entity("boost_subscription");
			subscription["boost_customerid"] = new EntityReference("contact", Guid.NewGuid());
			subscription["boost_productid"] = new EntityReference("boost_product", Guid.NewGuid());
			subscription["product.boost_name"] = new AliasedValue("product", "boost_name", topicId);

			OrgService.Setup(s => s.RetrieveMultiple(It.IsAny<QueryExpression>()))
					  .Returns(new EntityCollection(new[] { subscription }));

			// Contact record
			var contact = new Entity("contact");
			contact["emailaddress1"] = email;
			contact["fullname"] = "Test User";

			OrgService.Setup(s => s.Retrieve("contact", It.IsAny<Guid>(), It.IsAny<ColumnSet>()))
					  .Returns(contact);
		}
	}

	public static class SubscriptionFactoryTest
	{
		private static ISubscription _testInstance;

		public static void SetTestInstance(ISubscription instance)
		{
			_testInstance = instance;
		}

		public static ISubscription Create(string config)
		{
			if (_testInstance != null)
				return _testInstance;

			throw new NotImplementedException("Test double not configured for SubscriptionFactory.Create.");
		}
	}
}
