using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	public class SubscriptionPluginTestBase : PluginTestBase
	{
		protected EntityReference ArrangeSubscriptionEntity(
			string logicalName = "boost_subscription",
			Guid? subscriptionId = null,
			Guid? emailId = null,
			string subscriberEmail = "user@example.com",
			string productName = "Test Product",
			Guid? productId = null)
		{
			var id = subscriptionId ?? Guid.NewGuid();
			var emailRef = new EntityReference("boost_emailaddress", emailId ?? Guid.NewGuid());
			var productRef = new EntityReference("boost_product", productId ?? Guid.NewGuid());

			var subscription = new Entity(logicalName)
			{
				Id = id
			};


			subscription["boost_emailaddressid"] = emailRef;
			subscription["email.boost_emailaddress"] = new AliasedValue("email", "boost_emailaddress", subscriberEmail);

			subscription["boost_productid"] = productRef;
			subscription["product.boost_name"] = new AliasedValue("product", "boost_name", productName);

			PluginContextMock.Object.InputParameters["Target"] = new EntityReference(logicalName, id);

			OrgServiceMock
				.Setup(s => s.RetrieveMultiple(It.IsAny<QueryExpression>()))
				.Returns(new EntityCollection(new[] { subscription }));

			return new EntityReference(logicalName, id);
		}
	}
}
