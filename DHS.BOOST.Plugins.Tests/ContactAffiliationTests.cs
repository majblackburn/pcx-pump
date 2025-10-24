using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using DHS.BOOST.D365.Plugins;

namespace DHS.BOOST.Plugins.Tests
{
    [TestClass]
    public class ContactAffiliationTests
    {
        private Mock<IServiceProvider> _serviceProviderMock;
        private Mock<IPluginExecutionContext> _contextMock;
        private Mock<IOrganizationServiceFactory> _serviceFactoryMock;
        private Mock<IOrganizationService> _serviceMock;
        private Mock<ITracingService> _tracingServiceMock;

        [TestInitialize]
        public void TestInitialize()
        {
            _serviceProviderMock = new Mock<IServiceProvider>();
            _contextMock = new Mock<IPluginExecutionContext>();
            _serviceFactoryMock = new Mock<IOrganizationServiceFactory>();
            _serviceMock = new Mock<IOrganizationService>();
            _tracingServiceMock = new Mock<ITracingService>();

            _serviceProviderMock.Setup(x => x.GetService(typeof(IPluginExecutionContext)))
                .Returns(_contextMock.Object);
            _serviceProviderMock.Setup(x => x.GetService(typeof(IOrganizationServiceFactory)))
                .Returns(_serviceFactoryMock.Object);
            _serviceProviderMock.Setup(x => x.GetService(typeof(ITracingService)))
                .Returns(_tracingServiceMock.Object);
            _serviceFactoryMock.Setup(x => x.CreateOrganizationService(It.IsAny<Guid>()))
                .Returns(_serviceMock.Object);

            _contextMock.SetupGet(c => c.UserId).Returns(Guid.Empty);
            _contextMock.SetupGet(c => c.InputParameters).Returns(new ParameterCollection());
            _contextMock.SetupGet(c => c.PostEntityImages).Returns(new EntityImageCollection());
            _contextMock.SetupGet(c => c.PreEntityImages).Returns(new EntityImageCollection());
        }

        [TestMethod]
        public void Execute_WithNonContactAffiliationPrimaryEntity_ShouldReturnWithoutServiceCreate()
        {
            var plugin = new ContactAffiliation();

            _contextMock.SetupGet(c => c.PrimaryEntityName).Returns("contact"); // not boost_contactaffiliation
            _contextMock.SetupGet(c => c.MessageName).Returns("Create");
            _contextMock.SetupGet(c => c.InputParameters).Returns(new ParameterCollection { { "Target", new Entity("contact") } });

            plugin.Execute(_serviceProviderMock.Object);

            _serviceMock.Verify(s => s.Create(It.IsAny<Entity>()), Times.Never);
        }

        [TestMethod]
        public void CreateSubscription_NullService_ThrowsArgumentNullException()
        {
            var plugin = new ContactAffiliation();
            var tracing = _tracingServiceMock.Object;
            var affiliation = new Entity("boost_contactaffiliation");

            Assert.ThrowsException<ArgumentNullException>(() => plugin.CreateSubscription(null, tracing, affiliation));
        }

        [TestMethod]
        public void CreateSubscription_NullTracing_ThrowsArgumentNullException()
        {
            var plugin = new ContactAffiliation();
            var service = _serviceMock.Object;
            var affiliation = new Entity("boost_contactaffiliation");

            Assert.ThrowsException<ArgumentNullException>(() => plugin.CreateSubscription(service, null, affiliation));
        }

        [TestMethod]
        public void CreateSubscription_NullAffiliation_ThrowsInvalidPluginExecutionException()
        {
            var plugin = new ContactAffiliation();
            var service = _serviceMock.Object;
            var tracing = _tracingServiceMock.Object;

            Assert.ThrowsException<InvalidPluginExecutionException>(() => plugin.CreateSubscription(service, tracing, null));
        }

        [TestMethod]
        public void CreateSubscription_MissingContact_ThrowsInvalidPluginExecutionException()
        {
            var plugin = new ContactAffiliation();
            var service = _serviceMock.Object;
            var tracing = _tracing_serviceMock();
            var affiliation = new Entity("boost_contactaffiliation")
            {
                ["boost_organizationid"] = new EntityReference("account", Guid.NewGuid()) { Name = "Org" },
                ["boost_name"] = "Affil"
            };

            var ex = Assert.ThrowsException<InvalidPluginExecutionException>(() => plugin.CreateSubscription(service, tracing, affiliation));
            StringAssert.Contains(ex.Message, "Contact is required");
        }

        [TestMethod]
        public void CreateSubscription_MissingOrganization_ThrowsInvalidPluginExecutionException()
        {
            var plugin = new ContactAffiliation();
            var service = _serviceMock.Object;
            var tracing = _tracing_serviceMock();
            var affiliation = new Entity("boost_contactaffiliation")
            {
                ["boost_contactid"] = new EntityReference("contact", Guid.NewGuid()) { Name = "Test Contact" },
                ["boost_name"] = "Affil"
            };

            var ex = Assert.ThrowsException<InvalidPluginExecutionException>(() => plugin.CreateSubscription(service, tracing, affiliation));
            StringAssert.Contains(ex.Message, "Organization is required");
        }

        [TestMethod]
        public void CreateSubscription_ValidInputs_DoesNotThrow_AndDoesNotCreateWhenOrgHasNoDefaults()
        {
            var plugin = new ContactAffiliation();
            var tracing = _tracing_serviceMock();

            Guid contactId = Guid.NewGuid();
            var orgId = Guid.NewGuid();

            var affiliation = new Entity("boost_contactaffiliation")
            {
                ["boost_contactid"] = new EntityReference("contact", contactId) { Name = "Test Contact" },
                ["boost_organizationid"] = new EntityReference("account", orgId) { Name = "Test Org" },
                ["boost_name"] = "Affil",
                ["boost_startdate"] = DateTime.UtcNow,
                ["boost_enddate"] = DateTime.UtcNow.AddYears(1)
            };

            var emptyEmailCollection = new EntityCollection();
            var emptyOrgSubs = new EntityCollection();

            _serviceMock.SetupSequence(s => s.RetrieveMultiple(It.IsAny<QueryExpression>()))
                .Returns(emptyEmailCollection)
                .Returns(emptyOrgSubs);

            plugin.CreateSubscription(_serviceMock.Object, tracing, affiliation);

            _serviceMock.Verify(s => s.Create(It.IsAny<Entity>()), Times.Never);
        }

        // small helper to get the tracing mock object typed (avoids repeated casts in tests)
        private ITracingService _tracing_serviceMock()
        {
            return _tracingServiceMock.Object;
        }
    }
}