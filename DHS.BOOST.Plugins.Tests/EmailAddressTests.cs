using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Microsoft.Xrm.Sdk;
using DHS.BOOST.D365.Plugins;
using Microsoft.Xrm.Sdk.Query;

namespace DHS.BOOST.Plugins.Tests
{
    [TestClass]
    public class EmailAddressTests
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
            _contextMock.SetupGet(c => c.PreEntityImages).Returns(new EntityImageCollection());
            _contextMock.SetupGet(c => c.PostEntityImages).Returns(new EntityImageCollection());
        }

        [TestMethod]
        public void Execute_NullServiceProvider_ThrowsArgumentNullException()
        {
            var plugin = new EmailAddress();
            Assert.ThrowsException<ArgumentNullException>(() => plugin.Execute(null));
        }

        [TestMethod]
        public void Execute_WithNonBoostEmailTarget_ThrowsInvalidPluginExecutionException()
        {
            var plugin = new EmailAddress();
            var target = new Entity("contact") { Id = Guid.NewGuid() };
            var inputParameters = new ParameterCollection { { "Target", target } };

            _contextMock.SetupGet(c => c.InputParameters).Returns(inputParameters);
            _contextMock.SetupGet(c => c.MessageName).Returns("Create");
            _contextMock.SetupGet(c => c.PrimaryEntityName).Returns("contact");

            Assert.ThrowsException<InvalidPluginExecutionException>(() => plugin.Execute(_serviceProviderMock.Object));
        }

        [TestMethod]
        public void Execute_Create_WithBoostEmail_DoesNotThrow()
        {
            var plugin = new EmailAddress();
            var target = new Entity("boost_emailaddress") { Id = Guid.NewGuid() };
            var inputParameters = new ParameterCollection { { "Target", target } };

            _contextMock.SetupGet(c => c.InputParameters).Returns(inputParameters);
            _contextMock.SetupGet(c => c.MessageName).Returns("Create");
            _contextMock.SetupGet(c => c.PrimaryEntityName).Returns("boost_emailaddress");

            plugin.Execute(_serviceProviderMock.Object);
        }

        [TestMethod]
        public void Execute_Update_MissingPreImage_ThrowsInvalidPluginExecutionException()
        {
            var plugin = new EmailAddress();
            var target = new Entity("boost_emailaddress") { Id = Guid.NewGuid() };
            var inputParameters = new ParameterCollection { { "Target", target } };

            _contextMock.SetupGet(c => c.PreEntityImages).Returns(new EntityImageCollection());
            var postImage = new Entity("boost_emailaddress") { Id = target.Id };
            _contextMock.SetupGet(c => c.PostEntityImages).Returns(new EntityImageCollection { { "Image", postImage } });

            _contextMock.SetupGet(c => c.InputParameters).Returns(inputParameters);
            _contextMock.SetupGet(c => c.MessageName).Returns("Update");
            _contextMock.SetupGet(c => c.PrimaryEntityName).Returns("boost_emailaddress");

            Assert.ThrowsException<InvalidPluginExecutionException>(() => plugin.Execute(_serviceProviderMock.Object));
        }

        [TestMethod]
        public void Execute_Update_MissingPostImage_ThrowsInvalidPluginExecutionException()
        {
            var plugin = new EmailAddress();
            var target = new Entity("boost_emailaddress") { Id = Guid.NewGuid() };
            var inputParameters = new ParameterCollection { { "Target", target } };

            var preImage = new Entity("boost_emailaddress") { Id = target.Id };
            _contextMock.SetupGet(c => c.PreEntityImages).Returns(new EntityImageCollection { { "Image", preImage } });
            _contextMock.SetupGet(c => c.PostEntityImages).Returns(new EntityImageCollection());

            _contextMock.SetupGet(c => c.InputParameters).Returns(inputParameters);
            _contextMock.SetupGet(c => c.MessageName).Returns("Update");
            _contextMock.SetupGet(c => c.PrimaryEntityName).Returns("boost_emailaddress");

            Assert.ThrowsException<InvalidPluginExecutionException>(() => plugin.Execute(_serviceProviderMock.Object));
        }

        [TestMethod]
        public void Execute_Update_WithImages_WhenStateChangesToInactive_InvokesDisablePath()
        {
            var plugin = new EmailAddress();
            var target = new Entity("boost_emailaddress") { Id = Guid.NewGuid() };
            var inputParameters = new ParameterCollection { { "Target", target } };

            var preImage = new Entity("boost_emailaddress") { Id = target.Id };
            preImage["statecode"] = new OptionSetValue(0);

            var postImage = new Entity("boost_emailaddress") { Id = target.Id };
            postImage["statecode"] = new OptionSetValue(1);

            _contextMock.SetupGet(c => c.PreEntityImages).Returns(new EntityImageCollection { { "Image", preImage } });
            _contextMock.SetupGet(c => c.PostEntityImages).Returns(new EntityImageCollection { { "Image", postImage } });

            _contextMock.SetupGet(c => c.InputParameters).Returns(inputParameters);
            _contextMock.SetupGet(c => c.MessageName).Returns("Update");
            _contextMock.SetupGet(c => c.PrimaryEntityName).Returns("boost_emailaddress");

            _serviceMock.Setup(s => s.RetrieveMultiple(It.IsAny<QueryExpression>())).Returns(new EntityCollection());

            plugin.Execute(_serviceProviderMock.Object);

            _serviceMock.Verify(s => s.RetrieveMultiple(It.IsAny<QueryExpression>()), Times.AtLeastOnce);
        }

        [TestMethod]
        public void Execute_Delete_MissingPreImage_ThrowsInvalidPluginExecutionException()
        {
            var plugin = new EmailAddress();
            var target = new Entity("boost_emailaddress") { Id = Guid.NewGuid() };
            var inputParameters = new ParameterCollection { { "Target", target } };

            _contextMock.SetupGet(c => c.PreEntityImages).Returns(new EntityImageCollection());

            _contextMock.SetupGet(c => c.InputParameters).Returns(inputParameters);
            _contextMock.SetupGet(c => c.MessageName).Returns("Delete");
            _contextMock.SetupGet(c => c.PrimaryEntityName).Returns("boost_emailaddress");

            Assert.ThrowsException<InvalidPluginExecutionException>(() => plugin.Execute(_serviceProviderMock.Object));
        }

        [TestMethod]
        public void Execute_Delete_WithPreImage_DoesNotThrow()
        {
            var plugin = new EmailAddress();
            var target = new Entity("boost_emailaddress") { Id = Guid.NewGuid() };
            var inputParameters = new ParameterCollection { { "Target", target } };

            var preImage = new Entity("boost_emailaddress") { Id = target.Id };
            _contextMock.SetupGet(c => c.PreEntityImages).Returns(new EntityImageCollection { { "Image", preImage } });

            _contextMock.SetupGet(c => c.InputParameters).Returns(inputParameters);
            _contextMock.SetupGet(c => c.MessageName).Returns("Delete");
            _contextMock.SetupGet(c => c.PrimaryEntityName).Returns("boost_emailaddress");

            plugin.Execute(_serviceProviderMock.Object);
        }
    }
}