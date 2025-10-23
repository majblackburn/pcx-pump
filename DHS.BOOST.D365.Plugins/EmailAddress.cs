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

               

                switch (context.MessageName)
                {
                    case "Create":
                        HandleCreate(context, service, tracingService, curEmail);
                        break;
                    case "Update":
                        if (context.PreEntityImages.Contains("Image"))
                            preEmail = context.PreEntityImages["Image"];
                        else
                            throw new InvalidPluginExecutionException("Update processing requires a Pre Image for Email Address.");

                        if (context.PostEntityImages.Contains("Image"))
                            curEmail = context.PostEntityImages["Image"];
                        else
                            throw new InvalidPluginExecutionException("Update processing requires a Post Image for Email Address.");
                        HandleUpdate(context, service, tracingService, curEmail, preEmail);
                        break;
                    case "Delete":
                        if (context.PreEntityImages.Contains("Image"))
                            preEmail = context.PreEntityImages["Image"];
                        else
                            throw new InvalidPluginExecutionException("Delete processing requires a Pre Image for Email Address.");
                        HandleDelete(context, service, tracingService, preEmail);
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
            tracing.Trace("HandleCreate()");

            if (curEmail == null)
            {
                tracing.Trace("HandleCreate: target email entity is null. Exiting.");
                return;
            }

            // 1) Get boost_contactid contact attribute value from the email record
            EntityReference contactRef = null;
            contactRef = curEmail.GetAttributeValue<EntityReference>("boost_contactid");

            if (contactRef == null)
            {
                tracing.Trace("HandleCreate: 'boost_contactid' not present or not an EntityReference. No subscription created.");
                return;
            }

            tracing.Trace("HandleCreate: Found contact reference Id: {0}, LogicalName: {1}", contactRef.Id, contactRef.LogicalName);

            // 2) Retrieve boost_organizationid for this contact
            Entity contact = null;
            try
            {
                var columns = new ColumnSet(new[] { "boost_organizationid" });
                contact = service.Retrieve(contactRef.LogicalName, contactRef.Id, columns);
            }
            catch (Exception ex)
            {
                tracing.Trace("HandleCreate: Error retrieving contact {0}: {1}", contactRef.Id, ex.Message);
                throw;
            }

            if (contact == null)
            {
                tracing.Trace("HandleCreate: Contact could not be retrieved. Exiting.");
                return;
            }

            // Inspect retrieved customer lookup value(s) for logging
            EntityReference organizationRef = null;
            if (contact.Contains("boost_organizationid"))
                organizationRef = contact.GetAttributeValue<EntityReference>("boost_organizationid");
            
            tracing.Trace("HandleCreate: Contact retrieved. boost_customerid present: {0}", organizationRef != null);

            // 3) Call creationsubscription method with contact and org values
            try
            {
                // Assuming SubscriptionMethods.CreateSubscription(Entity contact, IOrganizationService service, ITracingService tracing)
                SubscriptionMethods.CreateSubscriptions("EmailAddress.HandleCreate", contactRef, organizationRef, service, tracing);
                tracing.Trace("HandleCreate: SubscriptionMethods.CreateSubscription invoked for contact {0}.", contact.Id);
            }
            catch (Exception ex)
            {
                tracing.Trace("HandleCreate: Error creating subscription for contact {0}: {1}", contact.Id, ex.Message);
                throw;
            }
        }

        private void HandleUpdate(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity postImage, Entity preImage)
        {
            tracing.Trace("HandleUpdate()");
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

            //todo: handle boost_emailaddress string change
        }

        private void HandleDelete(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity preImage)
        {
            tracing.Trace("HandleDelete()");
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

            //disable all related subscriptions.
            SubscriptionMethods.DisableSubscription(preImage.Id, service, tracing);
        }

        private void HandleSetState(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity preImage, Entity postImage)
        {
            tracing.Trace("HandleSetState()");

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
            SubscriptionMethods.DisableSubscription(preImage.Id, service, tracing);
        }

    }
}
