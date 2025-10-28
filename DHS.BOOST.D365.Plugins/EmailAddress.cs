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

        // Current supports:
        //1. Disable email will disable all corresponding subscriptions for that email address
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
                // Retrieve configured entity images if present
                Entity preImage = null;
                Entity postImage = null;

                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
                {
                    Entity curEmail = (Entity)context.InputParameters["Target"];
                    Entity preEmail = null;

                    // Ensure the target entity is of type "Email Address"
                    if (curEmail.LogicalName != "boost_emailaddress")
                    {
                        return; // ignore
                    }

                    tracingService.Trace("EmailAddress plugin started. Message: {0}, Stage: {1}, PrimaryEntityName: {2}", context.MessageName, context.Stage, context.PrimaryEntityName);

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
                        
                        default:
                            tracingService.Trace("EmailAddress plugin: Message {0} not handled.", context.MessageName);
                            break;
                    }
                }
                else if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference targetRef)
                {
                    switch (context.MessageName)
                    {
                        case "Delete":
                            if (context.PreEntityImages.Contains("Image"))
                                preImage = context.PreEntityImages["Image"];
                            else
                                throw new InvalidPluginExecutionException("Delete processing requires a Pre Image for Email Address.");
                            HandleDelete(context, service, tracingService, preImage);
                            break;
                        default:
                            tracingService.Trace("EmailAddress plugin: Message {0} not handled.", context.MessageName);
                            break;
                    }
                    tracingService.Trace("EmailAddress plugin: No target entity found in InputParameters.");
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
            //tracing.Trace("HandleCreate()");
            //todo: need to create subscription for this email address??? which org if so??
        }

        private void HandleUpdate(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity postImage, Entity preImage)
        {
            tracing.Trace("HandleUpdate()");
            
            //handle status change if there is
            SubscriptionMethods.OnStatusChange(postImage, preImage, service, tracing);
        }

        private void HandleDelete(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity preImage)
        {
            tracing.Trace("HandleDelete(): Email Deletion is currently not supported!");
            /*
            //todo: disable or delete all related subscriptions??
            */
        }
    }
}
