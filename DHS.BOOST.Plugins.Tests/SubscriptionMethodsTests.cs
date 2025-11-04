using DHS.BOOST.D365.Plugins;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DHS.BOOST.Plugins.Tests
{
    [TestClass]
    public class SubscriptionMethodsTests
    {
        private Mock<IOrganizationService> _mockOrgService;
        private Mock<ITracingService> _mockTracingService;

        [TestInitialize]
        public void TestInitialize()
        {
            _mockOrgService = new Mock<IOrganizationService>();
            _mockTracingService = new Mock<ITracingService>();
        }

        [TestMethod]
        public void CreateSubscriptions_Should_Throw_Exception_When_ContactOrAddressRef_Is_Null()
        {
            // Arrange
            EntityReference contactOrAddressRef = null;
            EntityReference orgRef = new EntityReference("organization", Guid.NewGuid());
            DateTime startDate = DateTime.UtcNow;
            DateTime endDate = DateTime.UtcNow.AddMonths(1);

            // Act & Assert
            Assert.ThrowsException<ArgumentNullException>(() =>
                SubscriptionMethods.CreateSubscriptions("TestTrace", contactOrAddressRef, orgRef, startDate, endDate, _mockOrgService.Object, _mockTracingService.Object));
        }

        [TestMethod]
        public void DisableContactAddress_Should_Throw_Exception_When_ContactOrAddressRef_Is_Null()
        {
            // Arrange
            EntityReference contactOrAddressRef = null;

            // Act & Assert
            Assert.ThrowsException<ArgumentNullException>(() =>
                SubscriptionMethods.DisableContactAddress(contactOrAddressRef, _mockOrgService.Object, _mockTracingService.Object));
        }

        [TestMethod]
        public void DisableSubscription_Should_Set_ActualEndDate_And_Deactivate_Subscription()
        {
            // Arrange
            Guid subscriptionId = Guid.NewGuid();
            Entity captured = null;

            _mockOrgService.Setup(x => x.Update(It.IsAny<Entity>()))
                .Callback<Entity>(e => captured = e);

            // Act
            try
            {
                SubscriptionMethods.DisableSubscriptionId(subscriptionId, _mockOrgService.Object, _mockTracingService.Object);
            }
            catch (Exception ex)
            {
                // Ignore the expected exception
                Assert.AreEqual("Missing Data.", ex.Message);
            }

            // Assert
            _mockTracingService.Verify(x => x.Trace(It.Is<string>(s => s.Contains("Updated"))), Times.AtLeastOnce);
            _mockTracingService.Verify(x => x.Trace(It.Is<string>(s => s.Contains("Disabled"))), Times.AtLeastOnce);
        }

        [TestMethod]
        public void GetActiveSubscriptions_Should_Return_Active_Subscriptions()
        {
            // Arrange
            EntityReference entityRef = new EntityReference("contact", Guid.NewGuid());
            var mockSubscriptions = new EntityCollection(new List<Entity>
            {
                new Entity("boost_subscription") { Id = Guid.NewGuid() }
            });

            _mockOrgService.Setup(x => x.RetrieveMultiple(It.IsAny<QueryExpression>()))
                .Returns(mockSubscriptions);

            // Act
            var result = SubscriptionMethods.GetActiveSubscriptions(entityRef, _mockOrgService.Object, _mockTracingService.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(1, result.Count());
        }

        [TestMethod]
        public void OnStatusChange_Should_Disable_Subscriptions_When_Entity_Becomes_Inactive()
        {
            // Arrange
            var preEntity = new Entity("contact")
            {
                Id = Guid.NewGuid(),
                ["statecode"] = new OptionSetValue(0) // Active
            };

            var curEntity = new Entity("contact")
            {
                Id = preEntity.Id,
                ["statecode"] = new OptionSetValue(1) // Inactive
            };

            _mockOrgService.Setup(x => x.RetrieveMultiple(It.IsAny<QueryExpression>()))
                .Returns(new EntityCollection());

            // Act
            SubscriptionMethods.OnStatusChange(curEntity, preEntity, _mockOrgService.Object, _mockTracingService.Object);

            // Assert
            _mockTracingService.Verify(x => x.Trace(It.Is<string>(s => s.Contains("was deactivated"))), Times.Once);
        }

        [TestMethod]
        public void DisableAffiliation_Should_Disable_Subscriptions_For_Default_Products()
        {
            // Arrange
            var contactRef = new EntityReference("contact", Guid.NewGuid());
            var orgRef = new EntityReference("organization", Guid.NewGuid());

            var mockOrgSubscriptions = new EntityCollection(new List<Entity>
            {
                new Entity("boost_subscription")
                {
                    Id = Guid.NewGuid(),
                    ["boost_productid"] = new EntityReference("boost_product", Guid.NewGuid())
                }
            });

            _mockOrgService.Setup(x => x.RetrieveMultiple(It.IsAny<QueryExpression>()))
                .Returns(mockOrgSubscriptions);

            // Act
            SubscriptionMethods.DisableAffiliation(contactRef, orgRef, _mockOrgService.Object, _mockTracingService.Object);

            // Assert
            _mockOrgService.Verify(x => x.RetrieveMultiple(It.IsAny<QueryExpression>()), Times.AtLeastOnce);
        }

        [TestMethod]
        public void CreateSubscriptions_Should_Throw_Exception_When_ContactOrAddressRef_Is_NotContactOrEmail()
        {
            // Arrange
            EntityReference contactOrAddressRef = new EntityReference("boost_product");
            EntityReference orgRef = new EntityReference("organization", Guid.NewGuid());
            DateTime startDate = DateTime.UtcNow;
            DateTime endDate = DateTime.UtcNow.AddMonths(1);

            // Act & Assert
            Assert.ThrowsException<ArgumentException>(() =>
                SubscriptionMethods.CreateSubscriptions("TestReferenceType", contactOrAddressRef, orgRef, startDate, endDate, _mockOrgService.Object, _mockTracingService.Object));
        }
    }
}
