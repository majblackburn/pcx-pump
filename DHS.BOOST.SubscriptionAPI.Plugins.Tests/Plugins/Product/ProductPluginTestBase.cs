using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	public class ProductPluginTestBase : PluginTestBase
	{
		protected EntityReference ArrangeProductEntity(
			string logicalName = "boost_product", 
			Guid? id = null, 
			string fullname = "Test Product")
		{
			var productId = id ?? Guid.NewGuid();
			var product = new Entity(logicalName)
			{
				Id = productId
			};

			if (!string.IsNullOrEmpty(fullname))
			{
				product["boost_name"] = fullname;
				product["boost_fullname"] = fullname;
				product["boost_abbreviation"] = "TP";
			}

			var targetRef = new EntityReference(logicalName, productId);
			PluginContextMock.Object.InputParameters["Target"] = targetRef;

			OrgServiceMock
				.Setup(s => s.Retrieve(logicalName, productId, It.IsAny<ColumnSet>()))
				.Returns(product);

			return targetRef;
		}
	}
}
