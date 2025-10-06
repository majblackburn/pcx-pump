using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Moq;
using DHS.BOOST.Plugins;

namespace Dhs.DOCS.Plugins.Tests
{
    [TestClass]
    public class ContactIntakePluginTests
    {
        private Mock<IServiceProvider> _serviceProviderMock;
        private Mock<IPluginExecutionContext> _contextMock;
        private Mock<IOrganizationServiceFactory> _serviceFactoryMock;
        private Mock<IOrganizationService> _serviceMock;
        private Mock<ITracingService> _tracingMock;

        private ContactIntakePlugin _plugin;

        [TestInitialize]
        public void Setup()
        {
            _serviceProviderMock = new Mock<IServiceProvider>();
            _contextMock = new Mock<IPluginExecutionContext>();
            _serviceFactoryMock = new Mock<IOrganizationServiceFactory>();
            _serviceMock = new Mock<IOrganizationService>();
            _tracingMock = new Mock<ITracingService>();

            _plugin = new ContactIntakePlugin();

            _serviceProviderMock.Setup(x => x.GetService(typeof(ITracingService))).Returns(_tracingMock.Object);
            _serviceProviderMock.Setup(x => x.GetService(typeof(IPluginExecutionContext))).Returns(_contextMock.Object);
            _serviceProviderMock.Setup(x => x.GetService(typeof(IOrganizationServiceFactory))).Returns(_serviceFactoryMock.Object);
            _serviceFactoryMock.Setup(x => x.CreateOrganizationService(It.IsAny<Guid>())).Returns(_serviceMock.Object);
        }

        [TestMethod]
        public void Execute_DoesNothing_WhenTargetIsMissing()
        {
            _contextMock.SetupGet(x => x.InputParameters).Returns(new ParameterCollection());

            _plugin.Execute(_serviceProviderMock.Object);

            _serviceMock.Verify(x => x.Create(It.IsAny<Entity>()), Times.Never);
        }

        [TestMethod]
        public void Execute_DoesNothing_WhenTargetIsNotEntity()
        {
            var parameters = new ParameterCollection { { "Target", "not-an-entity" } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(parameters);

            _plugin.Execute(_serviceProviderMock.Object);

            _serviceMock.Verify(x => x.Create(It.IsAny<Entity>()), Times.Never);
        }

        [TestMethod]
        public void Execute_DoesNothing_WhenTargetIsNotContactIntake()
        {
            var entity = new Entity("other_entity");
            var parameters = new ParameterCollection { { "Target", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(parameters);

            _plugin.Execute(_serviceProviderMock.Object);

            _serviceMock.Verify(x => x.Create(It.IsAny<Entity>()), Times.Never);
        }

        [TestMethod]
        public void Execute_DoesNothing_WhenProcControlFieldIsMissing()
        {
            var entity = new Entity("boost_contactintake");
            var parameters = new ParameterCollection { { "Target", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(parameters);

            _plugin.Execute(_serviceProviderMock.Object);

            _serviceMock.Verify(x => x.Create(It.IsAny<Entity>()), Times.Never);
        }

        [TestMethod]
        public void Execute_DoesNothing_WhenProcControlFieldIsFalse()
        {
            var entity = new Entity("boost_contactintake");
            entity["boost_processintake"] = false;
            var parameters = new ParameterCollection { { "Target", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(parameters);

            _plugin.Execute(_serviceProviderMock.Object);

            _serviceMock.Verify(x => x.Create(It.IsAny<Entity>()), Times.Never);
        }

        [TestMethod]
        public void Execute_CreatesContact_WhenProcControlFieldIsTrue()
        {
            var entity = new Entity("boost_contactintake");
            entity["boost_processintake"] = true;
            entity["boost_namefirst"] = "John";
            entity["boost_namelast"] = "Doe";
            var parameters = new ParameterCollection { { "Target", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(parameters);

            var createdContactId = Guid.NewGuid();
            _serviceMock.Setup(x => x.Create(It.Is<Entity>(e =>
                e.LogicalName == "contact" &&
                (string)e["firstname"] == "John" &&
                (string)e["lastname"] == "Doe"
            ))).Returns(createdContactId);

            _plugin.Execute(_serviceProviderMock.Object);

            _serviceMock.Verify(x => x.Create(It.Is<Entity>(c=>c.Contains("firstname") && c.Contains("lastname") && c.Attributes.Count == 2)), Times.Once);
            _tracingMock.Verify(x => x.Trace(It.Is<string>(s => s.Contains(createdContactId.ToString()))), Times.Once);
        }
    }
}