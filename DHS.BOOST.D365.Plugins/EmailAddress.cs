using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.Remoting.Services;

namespace DHS.BOOST.D365.Plugins
{
    public class EmailAddress : IPlugin
    {
        
        private const string IdOutputParameterName = "id";
        private const string LogicalNameToHandle = "boost_emailaddress";
        private const string PreImageName = "Image";
        private const string PostImageName = "Image";

        public void Execute(IServiceProvider serviceProvider)
        {
            if (serviceProvider == null) throw new ArgumentNullException(nameof(serviceProvider));

            var tracingService = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = null;
            IOrganizationServiceFactory factory = null;
            IOrganizationService service = null;

            try
            {
                context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
                factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
                service = factory.CreateOrganizationService(context.UserId);

                Entity curEmail = (Entity)context.InputParameters["Target"];
                Entity preEmail = null;
                tracingService.Trace("EmailAddress plugin started. Message: {0}, Stage: {1}, PrimaryEntityName: {2}", context.MessageName, context.Stage, context.PrimaryEntityName);
               
                // Ensure the target entity is of type "Email Address"
                if (curEmail.LogicalName != "boost_emailaddress")
                    throw new InvalidPluginExecutionException("This plugin must only be registered on emailaddress");

                // Retrieve configured entity images if present
                Entity preImage = null;
                Entity postImage = null;
                if (context.PreEntityImages != null && context.PreEntityImages.Contains(PreImageName) && context.PreEntityImages[PreImageName] is Entity pi)
                {
                    preImage = pi;
                    tracingService.Trace("PreImage '{0}' found.", PreImageName);
                }
                if (context.PostEntityImages != null && context.PostEntityImages.Contains(PostImageName) && context.PostEntityImages[PostImageName] is Entity po)
                {
                    postImage = po;
                    tracingService.Trace("PostImage '{0}' found.", PostImageName);
                }

                if (context.PreEntityImages.Contains("Image"))
                    preEmail = context.PreEntityImages["Image"];
                else
                    throw new InvalidPluginExecutionException("Update processing requires a Pre Image for Email Address.");
               
                if (context.PostEntityImages.Contains("Image"))
                    curEmail = context.PostEntityImages["Image"];
                else
                    throw new InvalidPluginExecutionException("Update processing requires a Post Image for Email Address.");



                switch (context.MessageName)
                {
                    case "Create":
                        HandleCreate(context, service, tracingService, curEmail);
                        break;
                    case "Update":
                        HandleUpdate(context, service, tracingService, curEmail, preEmail);
                        break;
                    case "Delete":
                        HandleDelete(context, service, tracingService, preEmail);
                        break;
                    case "SetState":
                    case "SetStateDynamicEntity":
                        HandleSetState(context, service, tracingService, curEmail, preEmail);
                        break;
                    default:
                        tracingService.Trace("EmailAddress plugin: Message {0} not handled.", context.MessageName);
                        break;
                }
            }
            catch (InvalidPluginExecutionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                tracingService?.Trace("EmailAddress plugin error: {0}", ex.ToString());
                throw new InvalidPluginExecutionException($"An error occurred in EmailAddress plugin: {ex.Message}", ex);
            }
        }

        private void HandleCreate(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity curEmail)
        {
            //TODO: Implement create logic if needed
 

        }

        private void HandleUpdate(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity preImage, Entity postImage)
        {
            if (!context.InputParameters.Contains("Target") || !(context.InputParameters["Target"] is Entity targetEntity))
            {
                tracing.Trace("Update handler: No target entity present.");
                return;
            }

            if (!string.Equals(targetEntity.LogicalName, LogicalNameToHandle, StringComparison.OrdinalIgnoreCase))
            {
                tracing.Trace("Update handler: Entity {0} is not {1}. Skipping.", targetEntity.LogicalName, LogicalNameToHandle);
                return;
            }

            tracing.Trace("Update handler: Processing update for entity id: {0}", context.PrimaryEntityId);

            //todo: update subscription if isFlag is changed for email?

            //handle status change if there is
            SubscriptionMethods.OnStatusChange(postImage, preImage, service, tracing);
        }

        private void HandleDelete(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity preImage)
        {
            // Delete should be registered in PreOperation and supply a PreImage named "PreDeletionImage"
            if (!(context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference targetRef))
            {
                tracing.Trace("Delete: Target not an EntityReference - exiting.");
                return;
            }
            if (context.PreEntityImages != null && context.PreEntityImages.Contains("Image"))
            {
                preImage = context.PreEntityImages["Image"];
                tracing.Trace("Delete: PreDeletionImage found.");
            }

            if (preImage == null)
            {
                tracing.Trace("Delete: no pre-values available.");
                return;
            }


            // TODO: archive the values, call external system, prevent deletion, etc.


            //disable related subscriptions
            //get related list of subscriptions and deactivate them
            IEnumerable<Entity> activeSubscriptions = SubscriptionMethods.GetActiveSubscriptions(new EntityReference("boost_emailaddress", preImage.Id), service, tracing);
            SubscriptionMethods.DisableSubscriptions(activeSubscriptions, service, tracing);
        }

        private void HandleSetState(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity preImage, Entity postImage)
        {
            // SetState typically uses EntityMoniker
            EntityReference entityMoniker = null;
            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference em)
            {
                entityMoniker = em;
            }
            else if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference t)
            {
                entityMoniker = t;
            }

            if (entityMoniker == null)
            {
                tracing.Trace("SetState handler: No EntityReference found.");
                return;
            }

            if (!string.Equals(entityMoniker.LogicalName, LogicalNameToHandle, StringComparison.OrdinalIgnoreCase))
            {
                tracing.Trace("SetState handler: Entity {0} is not {1}. Skipping.", entityMoniker.LogicalName, LogicalNameToHandle);
                return;
            }

            // Attempt to read state/status values if present
            object stateValue = null;
            object statusValue = null;
            if (context.InputParameters.Contains("State")) stateValue = context.InputParameters["State"];
            if (context.InputParameters.Contains("Status")) statusValue = context.InputParameters["Status"];
            if (context.InputParameters.Contains("StatusReason")) statusValue = context.InputParameters["StatusReason"];

            tracing.Trace("SetState handler: Entity {0} Id {1} - State: {2}; Status: {3}", entityMoniker.LogicalName, entityMoniker.Id, stateValue?.ToString() ?? "<null>", statusValue?.ToString() ?? "<null>");

            // Use images to decide additional logic
            if (preImage != null)
            {
                tracing.Trace("SetState handler: PreImage available. Inspecting email fields.");
                foreach (var kv in preImage.Attributes.Where(a => a.Key.IndexOf("email", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    tracing.Trace("SetState handler: PreImage '{0}' = '{1}'", kv.Key, kv.Value?.ToString() ?? "<null>");
                }
            }

            if (postImage != null)
            {
                tracing.Trace("SetState handler: PostImage available. Inspecting email fields.");
                foreach (var kv in postImage.Attributes.Where(a => a.Key.IndexOf("email", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    tracing.Trace("SetState handler: PostImage '{0}' = '{1}'", kv.Key, kv.Value?.ToString() ?? "<null>");
                }
            }

            //disable related subscriptions if deactivated is status is changed to Deactivated
            SubscriptionMethods.DisableContactAddress(entityMoniker, service, tracing);
        }

    }
}
