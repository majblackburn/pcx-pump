using Microsoft.Xrm.Sdk;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Provides a common base for Custom API plugins.
	/// Handles core initialization, entity resolution, and context setup for derived classes.
	/// </summary>
	/// <remarks>
	public abstract class CustomApiPluginBase : IPlugin
	{
		protected ITracingService TracingService { get; private set; }
		protected IPluginExecutionContext Context { get; private set; }
		protected IOrganizationService Service { get; private set; }
		protected EntityReference TargetRef { get; private set; }
		protected string Config { get; set; }

		/// <summary>
		/// 
		/// </summary>
		/// <param name="configJson">
		/// A JSON configuration string describing the subscription provider and its connection details 
		/// in the environment variable 'boost_SUBSCRIPTION_CONFIG'.
		/// Example:
		/// <code>
		/// {
		///   "providerType": "Granicus",
		///   "apiUrl": "https://example.com",
		///   "accountCode": "account123"
		///   "apiKey": "secret-key"
		/// }
		/// </code>
		/// </param>
		protected CustomApiPluginBase(string configJson = null)
		{
			Config = configJson;
		}

		/// <summary>
		/// Executes the core setup for Custom API plugins.
		/// </summary>
		/// <param name="serviceProvider">The service provider from the plugin runtime.</param>
		/// Initializes services, and validates the target entity.
		/// Derived plugins should call <c>base.Execute(serviceProvider)</c> before running their own logic.
		/// Throws <see cref="InvalidPluginExecutionException"/> if any required data is missing.
		/// </remarks>
		public virtual void Execute(IServiceProvider serviceProvider)
		{
			TracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
			Context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
			var serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
			Service = serviceFactory.CreateOrganizationService(Context.UserId);

			// Initialize a config from the environment variable, if not provided
			if (string.IsNullOrWhiteSpace(Config))
			{
				Config = EnvironmentHelper.GetVariableValue(Service, "boost_SUBSCRIPTION_CONFIG")
					?? throw new InvalidPluginExecutionException("Environment variable 'boost_SUBSCRIPTION_CONFIG' is required.");
			}
			// Validate Target
			if (!Context.InputParameters.Contains("Target"))
				throw new InvalidPluginExecutionException("Bound Custom API requires 'Target' entity reference.");

			TargetRef = Context.InputParameters["Target"] as EntityReference
				?? throw new InvalidPluginExecutionException("Target must be of type EntityReference.");

			TracingService.Trace($"Target Entity: {TargetRef.LogicalName} ({TargetRef.Id})");
		}
	}
}
