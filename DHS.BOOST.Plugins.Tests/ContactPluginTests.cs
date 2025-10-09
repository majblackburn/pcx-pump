using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Microsoft.Xrm.Sdk;
using DHS.BOOST.D365.Plugins;

namespace DHS.BOOST.Plugins.Tests
{
    [TestClass]
    public class ContactPluginTests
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
        }

        [TestMethod]
        public void Execute_WithCreateMessage_ShouldCreateEmailAndAffiliation()
        {
            // Arrange
            var plugin = new Contact();
            var target = new Entity("contact")
            {
                Id = Guid.NewGuid()
            };
            target["emailaddress1"] = "test@example.com";
            target["fullname"] = "Test User";
            target["boost_organizationid"] = new EntityReference("account", Guid.NewGuid());

            var inputParameters = new ParameterCollection
            {
                { "Target", target }
            };

            _contextMock.SetupGet(x => x.MessageName).Returns("Create");
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParameters);

            // Act
            plugin.Execute(_serviceProviderMock.Object);

            // Assert
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_emailaddress")), Times.Once);
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_contactaffiliation")), Times.Once);
        }

        [TestMethod]
        public void Execute_WithNonContactEntity_ShouldThrowException()
        {
            // Arrange
            var plugin = new Contact();
            var target = new Entity("account")
            {
                Id = Guid.NewGuid()
            };
            var inputParameters = new ParameterCollection
            {
                { "Target", target }
            };

            _contextMock.SetupGet(x => x.MessageName).Returns("Create");
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParameters);

            // Act & Assert
            Assert.ThrowsException<InvalidPluginExecutionException>(() =>
                plugin.Execute(_serviceProviderMock.Object));
        }

        [TestMethod]
        public void Execute_WithUpdateMessage_ShouldUpdateEmailIfChanged()
        {
            // Arrange
            var plugin = new Contact();
            var target = new Entity("contact")
            {
                Id = Guid.NewGuid()
            };
            target["emailaddress1"] = "";
        }
        public void Execute_withotherMessage_shouldReturnWithNoChange()
        {

            // Arrange
            var plugin = new Contact();
            var inputParameters = new ParameterCollection
            {
                { "Target", new Entity("contact") }
            };

            _contextMock.SetupGet(x => x.MessageName).Returns("SetState");
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParameters);

            // Act
            plugin.Execute(_serviceProviderMock.Object);

            // Assert
            _serviceMock.Verify(x => x.Create(It.IsAny<Entity>()), Times.Never);
        }
    }
}