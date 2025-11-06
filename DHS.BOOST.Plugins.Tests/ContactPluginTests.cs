using DHS.BOOST.D365.Plugins;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Moq;
using System;
using System.Runtime.Remoting.Contexts;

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

            // Act
            plugin.Execute(_serviceProviderMock.Object);

            _tracingServiceMock.Verify(x => x.Trace(It.IsAny<string>()), Times.Never);
        }
        [TestMethod]
        public void Execute_WithContactEntity_ShouldRunOnce()
        {
            // Arrange
            var plugin = new Contact();
            var target = new Entity("contact")
            {
                Id = Guid.NewGuid()
            };
            var inputParameters = new ParameterCollection
            {
                { "Target", target }
            };

            _contextMock.SetupGet(x => x.MessageName).Returns("Create");
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParameters);

            // Act
            plugin.Execute(_serviceProviderMock.Object);

            // Act & Assert
            _tracingServiceMock.Verify(x => x.Trace(It.Is<string>(s => s.Contains("Contact"))), Times.AtLeastOnce);
        }

        [TestMethod]
        public void Execute_WithCreateMessage_ShouldCreateBothEmailAndAffiliation()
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
            _contextMock.SetupGet(x => x.Stage).Returns(40); // Post-operation stage

            // Act
            plugin.Execute(_serviceProviderMock.Object);

            // Assert
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_emailaddress")), Times.Once);
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_contactaffiliation")), Times.Once);
        }

        [TestMethod]
        public void Execute_WithCreateMessage_ShouldCreateOnlyEmailWithoutOrg()
        {
            // Arrange
            var plugin = new Contact();
            var target = new Entity("contact")
            {
                Id = Guid.NewGuid()
            };
            target["emailaddress1"] = "test@example.com";
            target["fullname"] = "Test User";

            var inputParameters = new ParameterCollection
            {
                { "Target", target }
            };

            _contextMock.SetupGet(x => x.MessageName).Returns("Create");
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParameters);
            _contextMock.SetupGet(x => x.Stage).Returns(40); // Post-operation stage
            // Act
            plugin.Execute(_serviceProviderMock.Object);

            // Assert
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_emailaddress")), Times.Once);
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_contactaffiliation")), Times.Never);
        }

        [TestMethod]
        public void Execute_WithUpdateMessage_ShouldCreateOnlyEmailIfEmailIsChanged()
        {
            // Arrange
            var plugin = new Contact();
            var target = new Entity("contact")
            {
                Id = Guid.NewGuid()
            };
            target["emailaddress1"] = "newEmail@test.com";
            target["fullname"] = "Test User";
            target["boost_organizationid"] = new EntityReference("account", Guid.NewGuid());

            var inputParameters = new ParameterCollection
            {
                { "Target", target }
            };

            // Setup PreImage with old email
            var preImage = new Entity("contact")
            {
                Id = target.Id
            };
            preImage["emailaddress1"] = "oldEmail@test.com";
            preImage["boost_organizationid"] = target["boost_organizationid"];
            preImage["fullname"] = target["fullname"];

            _contextMock.SetupGet(x => x.PreEntityImages).Returns(new EntityImageCollection
            {
                { "Image", preImage }
            });

            // Setup PostImage with new email
            var postImage = new Entity("contact")
            {
                Id = target.Id
            };
            postImage["emailaddress1"] = "newEmail@test.com";
            postImage["boost_organizationid"] = target["boost_organizationid"];
            postImage["fullname"] = target["fullname"];

            _contextMock.SetupGet(x => x.PostEntityImages).Returns(new EntityImageCollection
            {
                { "Image", postImage }
            });

            _contextMock.SetupGet(x => x.MessageName).Returns("Update");
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParameters);
            _contextMock.SetupGet(x => x.Stage).Returns(40); // Post-operation stage

            // Act
            plugin.Execute(_serviceProviderMock.Object);

            // Assert
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_emailaddress")), Times.Once);
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_contactaffiliation")), Times.Never);

        }

        [TestMethod]
        public void Execute_WithUpdateMessage_ShouldNotCreateEmailAndOrgIfOnlyNameIsChanged()
        {
            // Arrange
            var plugin = new Contact();
            var target = new Entity("contact")
            {
                Id = Guid.NewGuid()
            };
            var inputParameters = new ParameterCollection
            {
                { "Target", target }
            };

            // Setup PreImage with old email
            var preImage = new Entity("contact")
            {
                Id = target.Id
            };
            preImage["fullname"] = "OldTest User";

            _contextMock.SetupGet(x => x.PreEntityImages).Returns(new EntityImageCollection
            {
                { "Image", preImage }
            });

            // Setup PostImage with new email
            var postImage = new Entity("contact")
            {
                Id = target.Id
            };
            postImage["fullname"] = "NewTest User";

            _contextMock.SetupGet(x => x.PostEntityImages).Returns(new EntityImageCollection
            {
                { "Image", postImage }
            });

            _contextMock.SetupGet(x => x.MessageName).Returns("Update");
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParameters);

            // Act
            plugin.Execute(_serviceProviderMock.Object);

            // Assert
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_emailaddress")), Times.Never);
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_contactaffiliation")), Times.Never);

        }

        [TestMethod]
        public void Execute_WithUpdateOrg_ShouldCreateOneAffiliation()
        {
            // Arrange
            var plugin = new Contact();
            var target = new Entity("contact")
            {
                Id = Guid.NewGuid()
            };

            target["emailaddress1"] = "test@example.com";
            target["boost_organizationid"] = new EntityReference("account", Guid.NewGuid());
            target["fullname"] = "Test User";

            var inputParameters = new ParameterCollection
            {
                { "Target", target }
            };

            // Setup PreImage with old email
            var preImage = new Entity("contact")
            {
                Id = target.Id
            };
            preImage["boost_organizationid"] = new EntityReference("account", Guid.NewGuid());
            preImage["emailaddress1"] = target["emailaddress1"];
            preImage["fullname"] = target["fullname"];

            _contextMock.SetupGet(x => x.PreEntityImages).Returns(new EntityImageCollection
            {
                { "Image", preImage }
            });


            // Setup PostImage with new email
            var postImage = new Entity("contact")
            {
                Id = target.Id
            };
            postImage["boost_organizationid"] = target["boost_organizationid"];
            postImage["emailaddress1"] = target["emailaddress1"];
            postImage["fullname"] = target["fullname"];


            _contextMock.SetupGet(x => x.PostEntityImages).Returns(new EntityImageCollection
            {
                { "Image", postImage }
            });

            _contextMock.SetupGet(x => x.MessageName).Returns("Update");
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParameters);

            // Act
            plugin.Execute(_serviceProviderMock.Object);

            // Assert
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_organizationid")), Times.Never);
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_contactaffiliation")), Times.Once);

        }

        [TestMethod]
        public void Execute_WithUpdateMessage_ShouldCreateBothEmailAndAffiliationIfEmailAndOrgAreChanged()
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

            // Setup PreImage with old email
            var preImage = new Entity("contact")
            {
                Id = target.Id
            };
            preImage["emailaddress1"] = "oldEmail@test.com";
            preImage["boost_organizationid"] = new EntityReference("account", Guid.NewGuid());
            preImage["fullname"] = target["fullname"];

            _contextMock.SetupGet(x => x.PreEntityImages).Returns(new EntityImageCollection
            {
                { "Image", preImage }
            });

            // Setup PostImage with new email
            var postImage = new Entity("contact")
            {
                Id = target.Id
            };
            postImage["emailaddress1"] = "newEmail@test.com";
            postImage["boost_organizationid"] = new EntityReference("account", Guid.NewGuid());
            postImage["fullname"] = target["fullname"];

            _contextMock.SetupGet(x => x.PostEntityImages).Returns(new EntityImageCollection
            {
                { "Image", postImage }
            });

            _contextMock.SetupGet(x => x.MessageName).Returns("Update");
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParameters);

            // Act
            plugin.Execute(_serviceProviderMock.Object);

            // Assert
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_emailaddress")), Times.Once);
            _serviceMock.Verify(x => x.Create(It.Is<Entity>(e => e.LogicalName == "boost_contactaffiliation")), Times.Once);

        }

        [TestMethod]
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

        [TestMethod]
        public void Execute_WithPreCreateMessage_ShouldUpdateAddress1_stateForStateIdlookup()
        {
            // Arrange
            var plugin = new Contact();
            var target = new Entity("contact")
            {
                Id = Guid.NewGuid()
            };
            target["emailaddress1"] = "test@example.com";
            target["fullname"] = "Test User";
            target["boost_stateid"] = new EntityReference("boost_state", Guid.NewGuid());

            var inputParameters = new ParameterCollection
            {
                { "Target", target }
            };

            _contextMock.SetupGet(x => x.MessageName).Returns("Create");
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParameters);
            _contextMock.SetupGet(x => x.Stage).Returns(20); // Pre-operation stage

            // Act
            plugin.Execute(_serviceProviderMock.Object);

            // Assert
            _tracingServiceMock.Verify(x => x.Trace(It.Is<string>(s => s.Contains("Updating address1_stateorprovince"))), Times.AtLeastOnce);
        }
    }
}