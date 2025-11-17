using System;
using System.Linq;
using Microsoft.Xrm.Sdk;

namespace SetDestrioApiStatusDate
{
    /// <summary>
    /// Updates 'boost_distroapistatusdate' whenever 'boost_distroapistatus' changes,
    /// but only for certain entities. Update AllowedEntities to support more entities.
    /// </summary>
    public class SetDistroapiStatusDate : IPlugin
    {
        // List of allowed entity logical names
        private static readonly string[] AllowedEntities = new[]
        {  
            "boost_emailaddress",
            "boost_product",
            "boost_publication",
            "boost_subscription"
            // Add more entity logical names as needed
        };
        private const string triggeredFieldName = "boost_distroapistatus";
        private const string updateFieldName = "boost_distroapistatusdate";
        public void Execute(IServiceProvider serviceProvider)
        {
            ITracingService tracing = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            IOrganizationService service = serviceFactory.CreateOrganizationService(context.UserId);

            try
            {
                // Ensure it runs only on Update message in Pre-operation stage
                if (!string.Equals(context.MessageName, "Update", StringComparison.OrdinalIgnoreCase))
                    return;

                if (context.Stage != 20) // 20 = Pre-operation
                    return;

                // Check if entity is in allowed list
                if (!AllowedEntities.Contains(context.PrimaryEntityName, StringComparer.OrdinalIgnoreCase))
                    return;

                // Ensure Target entity exists
                if (!(context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity targetEntity))
                    return;

               
                // Only run if boost_distroapistatus is included in update
                if (!targetEntity.Contains(triggeredFieldName))
                    return;

                // Get Pre-image for comparison
                Entity preImage = null;
                if (context.PreEntityImages.Contains("Image"))
                    preImage = (Entity)context.PreEntityImages["Image"];

                // Compare old and new values
                object oldValue = preImage?.Contains(triggeredFieldName) == true ? preImage[triggeredFieldName] : null;
                object newValue = targetEntity[triggeredFieldName];

                bool hasChanged = (oldValue == null && newValue != null) ||
                                  (oldValue != null && !oldValue.Equals(newValue));

                if (!hasChanged)
                    return;

                // Set timestamp (will be saved automatically with the update)
                targetEntity[updateFieldName] = DateTime.UtcNow;
                tracing.Trace($"Updated {context.PrimaryEntityName} for {updateFieldName}");
            }
            catch (Exception ex)
            {
                tracing.Trace("SetDestrioApiStatusDate Error: {0}", ex.ToString());
                throw new InvalidPluginExecutionException("An error occurred in SetDestrioApiStatusDate.", ex);
            }
        }
    }
}
