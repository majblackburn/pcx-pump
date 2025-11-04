using DHS.BOOST.SetName;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Moq;
using System;
using System.Web.Script.Serialization;

namespace PCX.ProAlert.Plugins.Custom.SetName.Tests
{
    [TestClass]
    public class SetNameTests
    {
        private Mock<IServiceProvider> _serviceProviderMock;
        private Mock<IPluginExecutionContext> _contextMock;
        private Mock<IOrganizationService> _serviceMock;
        private Mock<ITracingService> _loggerMock;
        private Mock<IOrganizationServiceFactory> _factoryMock;
        private Mock<IOrganizationService> _serviceSystemAccountMock;

        private SetName _pluginBase ;

        [ClassInitialize]
        public static void ClassInit(TestContext context)
        {
            // nothing needed here
        }

        private static EntityMetadata CreateEntityMetadataWithPrimaryName(string primaryName)
        {
            var metadata = new EntityMetadata();
            var prop = typeof(EntityMetadata).GetProperty("PrimaryNameAttribute");
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(metadata, primaryName);
            }
            else
            {
                // Use backing field if property is not settable
                var field = typeof(EntityMetadata).GetField("primaryNameAttribute", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null)
                    field.SetValue(metadata, primaryName);
            }
            return metadata;
        }

        [TestInitialize]
        public void Setup()
        {
            _serviceProviderMock = new Mock<IServiceProvider>();
            _contextMock = new Mock<IPluginExecutionContext>();
            _serviceMock = new Mock<IOrganizationService>();
            _loggerMock = new Mock<ITracingService>();
            _factoryMock = new Mock<IOrganizationServiceFactory>();
            _serviceSystemAccountMock = new Mock<IOrganizationService>();

            _contextMock.SetupGet(x => x.UserId).Returns(Guid.NewGuid());

             _serviceMock.Setup(s => s.Execute(It.IsAny<OrganizationRequest>()))
                .Returns((OrganizationRequest req) =>
                {
                    if (req is RetrieveEntityRequest retrieveEntityRequest)
                    {
                        return new RetrieveEntityResponse
                        {
                            Results = {
                                { "EntityMetadata", CreateEntityMetadataWithPrimaryName("name") }
                            }
                        };
                    }
                    return null;
                });
            _factoryMock.Setup(x => x.CreateOrganizationService(It.IsAny<Guid>())).Returns(_serviceMock.Object);

            _serviceProviderMock.Setup(x => x.GetService(typeof(IPluginExecutionContext))).Returns(_contextMock.Object);
            _serviceProviderMock.Setup(x => x.GetService(typeof(IOrganizationServiceFactory))).Returns(_factoryMock.Object);

            _serviceProviderMock.Setup(x => x.GetService(typeof(ITracingService))).Returns(_loggerMock.Object);


            _pluginBase = new SetName("firstname,lastname");
        }

        [TestMethod]
        [ExpectedException(typeof(InvalidPluginExecutionException))]
        public void Constructor_Throws_WhenUnsecureStringIsNullOrWhitespace()
        {
            new SetName(null);
        }

        [TestMethod]
        public void Execute_DoesNothing_WhenTargetIsNotEntity()
        {
            var inputParams = new ParameterCollection { { "Target", "not-an-entity" } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParams);

            _pluginBase.Execute(_serviceProviderMock.Object);

            
            _serviceMock.Verify(x => x.Create(It.IsAny<Entity>()), Times.Never);
            _serviceMock.Verify(x => x.Update(It.IsAny<Entity>()), Times.Never);
        }

        [TestMethod]
        public void Execute_DoesNothing_WhenConfigFormatIsInvalid()
        {
            var plugin = new SetName("{invalidJson");

            var entity = new Entity("testentity") { Id = Guid.NewGuid() };
            var inputParams = new ParameterCollection { { "Target", entity } };
            var image = new EntityImageCollection { { "Image", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParams);
            _contextMock.SetupGet(x => x.PostEntityImages).Returns(image);

            plugin.Execute(_serviceProviderMock.Object);

            _serviceMock.Verify(x => x.Update(It.IsAny<Entity>()), Times.Never);
            _serviceMock.Verify(x => x.Create(It.IsAny<Entity>()), Times.Never);
        }

        [TestMethod]
        public void Execute_SetsNameInPreOperation_WhenConcatenationSucceeds()
        {
            var entity = new Entity("testentity") { Id = Guid.NewGuid() };
            entity["firstname"] = "John";
            entity["lastname"] = "Doe";
            var inputParams = new ParameterCollection { { "Target", entity } };
            var image = new EntityImageCollection { { "Image", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParams);
            _contextMock.SetupGet(x => x.PostEntityImages).Returns(image);
            _contextMock.SetupGet(x => x.Stage).Returns(20); // PreOperation
            _contextMock.SetupGet(x => x.Mode).Returns(0);
            _contextMock.SetupGet(x => x.PrimaryEntityName).Returns("testentity");

            _pluginBase.Execute(_serviceProviderMock.Object);

            Assert.AreEqual("John - Doe", entity["name"]);
        }
        [TestMethod]
        public void Execute_SetsNameInPreOperation_UsesValuesFromPostImageWhenNotProvided()
        {
            var image = new Entity("testentity") { Id = Guid.NewGuid() };
            image["firstname"] = "John";
            image["lastname"] = "Doe";
            var update = new Entity("testentity") { Id = image.Id };
            update["firstname"] = "John"; // unchanged
            var inputParams = new ParameterCollection { { "Target", update } };
            var imageColl = new EntityImageCollection { { "Image", image } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParams);
            _contextMock.SetupGet(x => x.PostEntityImages).Returns(imageColl);
            _contextMock.SetupGet(x => x.Stage).Returns(40); // PreOperation
            _contextMock.SetupGet(x => x.Mode).Returns(0);
            _contextMock.SetupGet(x => x.PrimaryEntityName).Returns("testentity");

            _pluginBase.Execute(_serviceProviderMock.Object);

            _serviceMock.Verify(x => x.Update(It.Is<Entity>(e =>
                e.LogicalName == "testentity" &&
                e.Id == image.Id &&
                (string)e["name"] == "John - Doe"
            )), Times.Once);
        }

        [TestMethod]
        public void Execute_UpdatesEntityInPostOperation_WhenConcatenationSucceeds()
        {
            var entity = new Entity("testentity") { Id = Guid.NewGuid() };
            entity["firstname"] = "Jane";
            entity["lastname"] = "Smith";
            var inputParams = new ParameterCollection { { "Target", entity } };
            var image = new EntityImageCollection { { "Image", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParams);
            _contextMock.SetupGet(x => x.PostEntityImages).Returns(image);
            _contextMock.SetupGet(x => x.Stage).Returns(40); // PostOperation
            _contextMock.SetupGet(x => x.Mode).Returns(1);   // Async
            _contextMock.SetupGet(x => x.PrimaryEntityName).Returns("testentity");

            _pluginBase.Execute(_serviceProviderMock.Object);

            _serviceMock.Verify(x => x.Update(It.Is<Entity>(e =>
                e.LogicalName == "testentity" &&
                e.Id == entity.Id &&
                (string)e["name"] == "Jane - Smith"
            )), Times.Once);
        }

        [TestMethod]
        public void Execute_UpdatesEntityInPostOperation()
        {
            // Arrange
            var entity = new Entity("testentity") { Id = Guid.NewGuid() };
            entity["firstname"] = "Jane";
            entity["lastname"] = "Smith";
            var inputParams = new ParameterCollection { { "Target", entity } };
            var image = new EntityImageCollection { { "Image", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParams);
            _contextMock.SetupGet(x => x.PostEntityImages).Returns(image);
            _contextMock.SetupGet(x => x.Stage).Returns(40); // PostOperation
            _contextMock.SetupGet(x => x.Mode).Returns(0);   // Synchronous
            _contextMock.SetupGet(x => x.PrimaryEntityName).Returns("testentity");

            // Act
            _pluginBase.Execute(_serviceProviderMock.Object);

            // Assert: Update was called with the correct entity
            _serviceMock.Verify(x => x.Update(It.Is<Entity>(e =>
                e.LogicalName == "testentity" &&
                e.Id == entity.Id &&
                (string)e["name"] == "Jane - Smith"
            )), Times.Once);
        }

        [TestMethod]
        public void Execute_DoesNotOverrideName_WhenOverrideIfSetIsFalse()
        {
            var config = new ConfigFormat
            {
                Format = "{firstname} {lastname}",
                TargetFieldName = "name",
                OverrideIfSet = false
            };
            var configJson = new JavaScriptSerializer().Serialize(config);
            var plugin = new SetName(configJson);

            var entity = new Entity("testentity") { Id = Guid.NewGuid() };
            entity["name"] = "Already Set";
            entity["firstname"] = "Alice";
            entity["lastname"] = "Brown";
            var inputParams = new ParameterCollection { { "Target", entity } };
            var image = new EntityImageCollection { { "Image", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParams);
            _contextMock.SetupGet(x => x.PostEntityImages).Returns(image);
            _contextMock.SetupGet(x => x.Stage).Returns(20);
            _contextMock.SetupGet(x => x.Mode).Returns(0);
            _contextMock.SetupGet(x => x.PrimaryEntityName). Returns("testentity");

            plugin.Execute(_serviceProviderMock.Object);

            Assert.AreEqual("Already Set", entity["name"]);
        }

        [TestMethod]
        public void Execute_ComplexFormattingRequest()
        {
            var config = new ConfigFormat
            {
                Format = "{firstname} and then {lastname}",
                TargetFieldName = "name",
                OverrideIfSet = true
            };
            var configJson = new JavaScriptSerializer().Serialize(config);
            var plugin = new SetName(configJson);

            var entity = new Entity("testentity") { Id = Guid.NewGuid() };
            entity["name"] = "Already Set";
            entity["firstname"] = "Alice {lastname}";
            entity["lastname"] = "Brown";
            var inputParams = new ParameterCollection { { "Target", entity } };
            var image = new EntityImageCollection { { "Image", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParams);
            _contextMock.SetupGet(x => x.PostEntityImages).Returns(image);
            _contextMock.SetupGet(x => x.Stage).Returns(40);
            _contextMock.SetupGet(x => x.Mode).Returns(0);
            _contextMock.SetupGet(x => x.PrimaryEntityName).Returns("testentity");

            plugin.Execute(_serviceProviderMock.Object);

            // Assert: Update was called with the correct entity
            _serviceMock.Verify(x => x.Update(It.Is<Entity>(e =>
                e.LogicalName == "testentity" &&
                e.Id == entity.Id &&
                (string)e["name"] == "Alice Brown and then Brown"
            )), Times.Once);

        }

        [TestMethod]
        public void Execute_SetsNameInPreOperation_WithoutUpdateCall()
        {
            // Arrange
            var entity = new Entity("testentity") { Id = Guid.NewGuid() };
            entity["firstname"] = "John";
            entity["lastname"] = "Doe";
            var inputParams = new ParameterCollection { { "Target", entity } };
            var image = new EntityImageCollection { { "Image", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParams);
            _contextMock.SetupGet(x => x.PostEntityImages).Returns(image);
            _contextMock.SetupGet(x => x.Stage).Returns(20); // PreOperation
            _contextMock.SetupGet(x => x.Mode).Returns(0);   // Synchronous
            _contextMock.SetupGet(x => x.PrimaryEntityName).Returns("testentity");

            // Act
            _pluginBase.Execute(_serviceProviderMock.Object);

            // Assert: The entity is modified directly, no Update call
            Assert.AreEqual("John - Doe", entity["name"]);
            _serviceMock.Verify(x => x.Update(It.IsAny<Entity>()), Times.Never);
        }

        [TestMethod]
        public void Execute_MergesPreImageFieldsIntoTargetEntity()
        {
            // Arrange
            var config = new ConfigFormat
            {
                Format = "{firstname} {lastname}",
                TargetFieldName = "name",
                OverrideIfSet = true
            };
            var configJson = new JavaScriptSerializer().Serialize(config);
            var plugin = new SetName(configJson);

            // PreImage has both fields, Target only has one
            var preImage = new Entity("testentity") { Id = Guid.NewGuid() };
            preImage["firstname"] = "PreFirst";
            preImage["lastname"] = "PreLast";

            var target = new Entity("testentity") { Id = preImage.Id };
            target["firstname"] = "TargetFirst"; // Only firstname is set on target

            var inputParams = new ParameterCollection { { "Target", target } };
            var preImageCollection = new EntityImageCollection { { "Image", preImage } };

            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParams);
            _contextMock.SetupGet(x => x.PreEntityImages).Returns(preImageCollection);
            _contextMock.SetupGet(x => x.Stage).Returns(20); // PreOperation
            _contextMock.SetupGet(x => x.Mode).Returns(0);
            _contextMock.SetupGet(x => x.PrimaryEntityName).Returns("testentity");

            // Act
            plugin.Execute(_serviceProviderMock.Object);

            // Assert: After merging, both fields should be available and used in the name
            Assert.AreEqual("TargetFirst PreLast", target["name"]);
        }
        [TestMethod]
        public void Execute_ComplexFormattingRequest_withRequiredAll()
        {
            var config = new ConfigFormat
            {
                Format = "{firstname} and then {lastname}",
                TargetFieldName = "name",
                OverrideIfSet = true,
                RequireAll = true
            };
            var configJson = new JavaScriptSerializer().Serialize(config);
            var plugin = new SetName(configJson);

            var entity = new Entity("testentity") { Id = Guid.NewGuid() };
            entity["name"] = "Already Set";
            entity["firstname"] = "Alice {lastname}";
            entity["lastname"] = "Brown";
            var inputParams = new ParameterCollection { { "Target", entity } };
            var image = new EntityImageCollection { { "Image", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParams);
            _contextMock.SetupGet(x => x.PostEntityImages).Returns(image);
            _contextMock.SetupGet(x => x.Stage).Returns(40);
            _contextMock.SetupGet(x => x.Mode).Returns(0);
            _contextMock.SetupGet(x => x.PrimaryEntityName).Returns("testentity");

            plugin.Execute(_serviceProviderMock.Object);

            // Assert: Update was called with the correct entity
            _serviceMock.Verify(x => x.Update(It.Is<Entity>(e =>
                e.LogicalName == "testentity" &&
                e.Id == entity.Id &&
                (string)e["name"] == "Alice Brown and then Brown"
            )), Times.Once);

        }
        [TestMethod]
        public void Execute_ComplexFormattingRequest_withoutRequiredAll()
        {
            var config = new ConfigFormat
            {
                Format = "{firstname} and then",
                TargetFieldName = "name",
                OverrideIfSet = true
            };
            var configJson = new JavaScriptSerializer().Serialize(config);
            var plugin = new SetName(configJson);

            var entity = new Entity("testentity") { Id = Guid.NewGuid() };
            entity["name"] = "Already Set";
            entity["firstname"] = "Alice";
            entity["lastname"] = "Brown";
            var inputParams = new ParameterCollection { { "Target", entity } };
            var image = new EntityImageCollection { { "Image", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParams);
            _contextMock.SetupGet(x => x.PostEntityImages).Returns(image);
            _contextMock.SetupGet(x => x.Stage).Returns(40);
            _contextMock.SetupGet(x => x.Mode).Returns(0);
            _contextMock.SetupGet(x => x.PrimaryEntityName).Returns("testentity");

            plugin.Execute(_serviceProviderMock.Object);

            // Assert: Update was called with the correct entity
            _serviceMock.Verify(x => x.Update(It.Is<Entity>(e =>
                e.LogicalName == "testentity" &&
                e.Id == entity.Id &&
                (string)e["name"] == "Alice and then"
            )), Times.Once);

        }
        [TestMethod]
        public void Execute_ComplexFormattingRequest_withRequiredAllAndMissingValue()
        {
            var config = new ConfigFormat
            {
                Format = "{firstname} and then {lastname}",
                TargetFieldName = "name",
                OverrideIfSet = true,
                RequireAll = true
            };
            var configJson = new JavaScriptSerializer().Serialize(config);
            var plugin = new SetName(configJson);

            var entity = new Entity("testentity") { Id = Guid.NewGuid() };
            entity["name"] = "Already Set";
            entity["firstname"] = "Alice";
            var inputParams = new ParameterCollection { { "Target", entity } };
            var image = new EntityImageCollection { { "Image", entity } };
            _contextMock.SetupGet(x => x.InputParameters).Returns(inputParams);
            _contextMock.SetupGet(x => x.PostEntityImages).Returns(image);
            _contextMock.SetupGet(x => x.Stage).Returns(40);
            _contextMock.SetupGet(x => x.Mode).Returns(0);
            _contextMock.SetupGet(x => x.PrimaryEntityName).Returns("testentity");

            plugin.Execute(_serviceProviderMock.Object);

            // Assert: Update was called with the correct entity
            _loggerMock.Verify(x => x.Trace(It.Is<string>(s => s.Equals("missing keys detected, not updating"))));

        }
    }
}