using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xrm.Sdk;
using Moq;
using System;

public abstract class PluginTestBase
{
	protected const string DefaultProvider = "{\"providerType\":\"mock\"}";
	protected const string InvalidJsonProvider = "{";

	protected Mock<IServiceProvider> ServiceProviderMock;
	protected Mock<IOrganizationServiceFactory> ServiceFactoryMock;
	protected Mock<IOrganizationService> OrgServiceMock;
	protected Mock<IPluginExecutionContext> PluginContextMock;
	protected Mock<ITracingService> TracingServiceMock;

	[TestInitialize]
	public void TestInit()
	{
		ServiceProviderMock = new Mock<IServiceProvider>();
		ServiceFactoryMock = new Mock<IOrganizationServiceFactory>();
		OrgServiceMock = new Mock<IOrganizationService>();
		PluginContextMock = new Mock<IPluginExecutionContext>();
		TracingServiceMock = new Mock<ITracingService>();

		ServiceFactoryMock
			.Setup(f => f.CreateOrganizationService(It.IsAny<Guid?>()))
			.Returns(OrgServiceMock.Object);

		ServiceProviderMock
			.Setup(s => s.GetService(typeof(IOrganizationServiceFactory)))
			.Returns(ServiceFactoryMock.Object);

		ServiceProviderMock
			.Setup(s => s.GetService(typeof(IPluginExecutionContext)))
			.Returns(PluginContextMock.Object);

		ServiceProviderMock
			.Setup(s => s.GetService(typeof(ITracingService)))
			.Returns(TracingServiceMock.Object);

		PluginContextMock.SetupAllProperties();
		PluginContextMock.Setup(c => c.InputParameters).Returns(new ParameterCollection());
		PluginContextMock.Setup(c => c.OutputParameters).Returns(new ParameterCollection());
		PluginContextMock.Setup(c => c.SharedVariables).Returns(new ParameterCollection());
	}

	protected void ExecutePlugin(IPlugin plugin)
	{
		plugin.Execute(ServiceProviderMock.Object);
	}
}