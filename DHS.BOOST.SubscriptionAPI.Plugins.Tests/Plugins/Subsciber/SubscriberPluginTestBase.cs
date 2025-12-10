using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Moq;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins.Tests
{
	public class SubscriberPluginTestBase : PluginTestBase
	{
		protected EntityReference ArrangeSubscriberEntity(
			string logicalName = "boost_emailaddress",
			Guid? id = null,
			string subscriberEmail = "user@example.com")
		{
			var emailAddressId = id ?? Guid.NewGuid();
			var emailAddress = new Entity(logicalName)
			{
				Id = emailAddressId
			};

			if (!string.IsNullOrEmpty(subscriberEmail))
			{
				emailAddress["boost_name"] = subscriberEmail;
				emailAddress["boost_emailaddress"] = subscriberEmail;
			}

			var targetRef = new EntityReference(logicalName, emailAddressId);
			PluginContextMock.Object.InputParameters["Target"] = targetRef;

			OrgServiceMock
			.Setup(s => s.Retrieve(logicalName, emailAddressId, It.IsAny<ColumnSet>()))
			.Returns(emailAddress);

			return targetRef;
		}
	}
}
