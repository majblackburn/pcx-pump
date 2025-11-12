using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	/// <summary>
	/// Base class for subscription plugin tests.
	/// Provides mocks for CRM services, tracing, and context.
	/// Supports injecting a custom subscription configuration for testing.
	/// </summary>
	public abstract class SubscriptionPluginTestBase
	{
		protected Mock<IServiceProvider> ServiceProvider;
		protected Mock<IPluginExecutionContext> Context;
		protected Mock<ITracingService> Tracing;
		protected Mock<IOrganizationServiceFactory> ServiceFactory;
		protected Mock<IOrganizationService> OrgService;

		/// <summary>
		/// Optional JSON config to inject into SubscriptionFactory for testing.
		/// </summary>
		protected string SubscriptionConfigJson;

		[TestInitialize]
		public void BaseInitialize()
		{
			ServiceProvider = new Mock<IServiceProvider>();
			Context = new Mock<IPluginExecutionContext>();
			Tracing = new Mock<ITracingService>();
			ServiceFactory = new Mock<IOrganizationServiceFactory>();
			OrgService = new Mock<IOrganizationService>();

			// Setup property backing for Input/OutputParameters
			Context.SetupAllProperties();
			var inputParameters = new ParameterCollection();
			var outputParameters = new ParameterCollection();
			Context.SetupGet(c => c.InputParameters).Returns(inputParameters);
			Context.SetupGet(c => c.OutputParameters).Returns(outputParameters);
			Context.SetupGet(c => c.UserId).Returns(Guid.NewGuid());

			// Setup service provider mocks
			ServiceProvider.Setup(sp => sp.GetService(typeof(IPluginExecutionContext)))
						   .Returns(Context.Object);
			ServiceProvider.Setup(sp => sp.GetService(typeof(ITracingService)))
						   .Returns(Tracing.Object);
			ServiceProvider.Setup(sp => sp.GetService(typeof(IOrganizationServiceFactory)))
						   .Returns(ServiceFactory.Object);

			EnsureOrgServiceLinked();

			// Default test config
			if (SubscriptionConfigJson == null)
			{
				SubscriptionConfigJson = @"{""providerType"":""Mock""}";
			}
		}

		/// <summary>
		/// Ensures the ServiceFactory is always returning the same OrgService mock.
		/// Call this once in BaseInitialize or whenever the factory needs to be re-linked.
		/// </summary>
		protected void EnsureOrgServiceLinked()
		{
			ServiceFactory.Setup(f => f.CreateOrganizationService(It.IsAny<Guid>()))
						  .Returns(OrgService.Object);
		}

		/// <summary>
		/// Helper to mock a subscription record for a user/customer.
		/// Populates Context.InputParameters["Target"] and OrgService mock data.
		/// </summary>
		protected void SetupUserSubscription(string email = "user@example.com", string topicId = "topic123")
		{
			var targetRef = new EntityReference("boost_subscription", Guid.NewGuid());
			Context.Object.InputParameters["Target"] = targetRef;

			var subscription = new Entity("boost_subscription") { Id = targetRef.Id };
			subscription["boost_emailaddressid"] = new EntityReference("boost_emailaddress", Guid.NewGuid());
			subscription["boost_productid"] = new EntityReference("boost_product", Guid.NewGuid());
			subscription["email.boost_emailaddress"] = new AliasedValue("email", "boost_emailaddress", email);
			subscription["product.boost_name"] = new AliasedValue("product", "boost_name", topicId);

			OrgService.Setup(s => s.RetrieveMultiple(It.IsAny<QueryExpression>()))
					  .Returns(new EntityCollection(new[] { subscription }));

			// Ensure the factory always returns this OrgService mock
			EnsureOrgServiceLinked();
		}
	}
}



//using Microsoft.VisualStudio.TestTools.UnitTesting;
//using Microsoft.Xrm.Sdk;
//using Microsoft.Xrm.Sdk.Query;
//using Moq;
//using System;

//namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
//{
//	/// <summary>
//	/// Base class for subscription plugin tests.
//	/// Provides mocks for CRM services, tracing, and context.
//	/// Supports injecting a custom subscription configuration for testing.
//	/// </summary>
//	public abstract class SubscriptionPluginTestBase
//	{
//		protected Mock<IServiceProvider> ServiceProvider;
//		protected Mock<IPluginExecutionContext> Context;
//		protected Mock<ITracingService> Tracing;
//		protected Mock<IOrganizationServiceFactory> ServiceFactory;
//		protected Mock<IOrganizationService> OrgService;

//		/// <summary>
//		/// Optional JSON config to inject into SubscriptionFactory for testing.
//		/// </summary>
//		protected string SubscriptionConfigJson;

//		[TestInitialize]
//		public void BaseInitialize()
//		{
//			ServiceProvider = new Mock<IServiceProvider>();
//			Context = new Mock<IPluginExecutionContext>();
//			Tracing = new Mock<ITracingService>();
//			ServiceFactory = new Mock<IOrganizationServiceFactory>();
//			OrgService = new Mock<IOrganizationService>();

//			// Setup property backing for Input/OutputParameters
//			Context.SetupAllProperties();
//			var inputParameters = new ParameterCollection();
//			var outputParameters = new ParameterCollection();
//			Context.SetupGet(c => c.InputParameters).Returns(inputParameters);
//			Context.SetupGet(c => c.OutputParameters).Returns(outputParameters);
//			Context.SetupGet(c => c.UserId).Returns(Guid.NewGuid());

//			// Setup service provider mocks
//			ServiceProvider.Setup(sp => sp.GetService(typeof(IPluginExecutionContext)))
//						   .Returns(Context.Object);
//			ServiceProvider.Setup(sp => sp.GetService(typeof(ITracingService)))
//						   .Returns(Tracing.Object);
//			ServiceProvider.Setup(sp => sp.GetService(typeof(IOrganizationServiceFactory)))
//						   .Returns(ServiceFactory.Object);
//			ServiceFactory.Setup(f => f.CreateOrganizationService(It.IsAny<Guid>()))
//						  .Returns(OrgService.Object);

//			// Default test config
//			if (SubscriptionConfigJson == null)
//			{
//				SubscriptionConfigJson = @"{""providerType"":""Mock""}";
//			}
//		}

//		///// <summary>
//		///// Helper to mock a subscription record for a customer.
//		///// </summary>
//		protected void SetupUserSubscription(string email = "user@example.com", string topicId = "topic123")
//		{
//			var targetRef = new EntityReference("boost_subscription", Guid.NewGuid());
//			Context.Object.InputParameters["Target"] = targetRef;

//			var subscription = new Entity("boost_subscription") { Id = targetRef.Id };
//			subscription["boost_emailaddressid"] = new EntityReference("boost_emailaddress", Guid.NewGuid());
//			subscription["boost_productid"] = new EntityReference("boost_product", Guid.NewGuid());
//			subscription["email.boost_emailaddress"] = new AliasedValue("email", "boost_emailaddress", email);
//			subscription["product.boost_name"] = new AliasedValue("product", "boost_name", topicId);

//			OrgService.Setup(s => s.RetrieveMultiple(It.IsAny<QueryExpression>()))
//					  .Returns(new EntityCollection(new[] { subscription }));

//			ServiceFactory.Setup(f => f.CreateOrganizationService(It.IsAny<Guid>()))
//						  .Returns(OrgService.Object);
//		}

//	}
//}