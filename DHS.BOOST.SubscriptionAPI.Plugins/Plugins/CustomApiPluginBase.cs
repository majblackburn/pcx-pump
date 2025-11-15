using Microsoft.Xrm.Sdk;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Base class for all Custom API plugins.
	/// Handles context initialization, tracing, config loading, and Target validation.
	/// </summary>
	public abstract class CustomApiPluginBase : IPlugin
	{
		protected ITracingService TracingService { get; private set; }
		protected IPluginExecutionContext Context { get; private set; }
		protected IOrganizationService OrganizationService { get; private set; }
		protected EntityReference TargetRef { get; private set; }
		protected string Config { get; private set; }

		/// <summary>
		/// Creates a new instance configured optionally with a JSON string.
		/// </summary>
		protected CustomApiPluginBase(string jsonConfig = null)
		{
			Config = jsonConfig;
		}

		/// <summary>
		/// Core plugin execution used by all derived classes.
		/// Initializes tracing, context, organization service, configuration, and validates the Target parameter.
		/// </summary>
		public virtual void Execute(IServiceProvider serviceProvider)
		{
			try
			{
				if (serviceProvider == null)
					throw new InvalidPluginExecutionException("Service provider is null.");

				TracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
				Context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
				var serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
				OrganizationService = serviceFactory.CreateOrganizationService(Context.UserId);

				// Load config from environment variable if not provided
				if (string.IsNullOrWhiteSpace(Config))
				{
					Config = EnvironmentHelper.GetVariableValue(OrganizationService, "boost_SUBSCRIPTION_CONFIG");
					if (string.IsNullOrWhiteSpace(Config))
						throw new InvalidPluginExecutionException("Environment variable 'boost_SUBSCRIPTION_CONFIG' is missing.");
				}

				// Validate Target (restore old message so tests pass)
				if (!Context.InputParameters.Contains("Target"))
					throw new InvalidPluginExecutionException("Bound Custom API requires 'Target' entity reference.");

				TargetRef = Context.InputParameters["Target"] as EntityReference
					?? throw new InvalidPluginExecutionException("'Target' must be an EntityReference.");

				TracingService.Trace("[CustomApiPluginBase] Target: {0} ({1})", TargetRef.LogicalName, TargetRef.Id);
			}
			catch (Exception)
			{
				// Let derived plugin handle OutputParameters
				throw;
			}
		}
	}
}
