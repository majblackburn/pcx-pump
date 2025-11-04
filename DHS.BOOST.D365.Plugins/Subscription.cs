using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.Remoting.Services;

namespace DHS.BOOST.D365.Plugins
{
    public class Subscription : IPlugin
    {
        private const string LogicalNameToHandle = "boost_subscription";
        private const string PreImageName = "Image";
        private const string PostImageName = "Image";

        // Current supports:
        //1. Disable subscription: set Actual End Date to today
        //2. Enable subscription: clear Actual End Date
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
                    Entity curSubscription = (Entity)context.InputParameters["Target"];
                    Entity preSubscription = null;

                    // Ensure the target entity is of type "Subscription"
                    if (curSubscription.LogicalName != "boost_subscription")
                    {
                        return;//ignore
                    }

                    tracingService.Trace("Subscription plugin started. Message: {0}, Stage: {1}, PrimaryEntityName: {2}", context.MessageName, context.Stage, context.PrimaryEntityName);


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
                            HandleCreate(context, service, tracingService, curSubscription);
                            break;
                        case "Update":
                            if (context.PreEntityImages.Contains("Image"))
                                preSubscription = context.PreEntityImages["Image"];
                            else
                                throw new InvalidPluginExecutionException("Update processing requires a Pre Image for Subscription.");

                            if (context.PostEntityImages.Contains("Image"))
                                curSubscription = context.PostEntityImages["Image"];

                            HandleUpdate(context, service, tracingService, curSubscription, preSubscription);
                            break;
                        case "Delete":
                            if (context.PreEntityImages.Contains("Image"))
                                preSubscription = context.PreEntityImages["Image"];
                            else
                                throw new InvalidPluginExecutionException("Delete processing requires a Pre Image for Subscription.");
                            HandleDelete(context, service, tracingService, preSubscription);
                            break;
                        default:
                            tracingService.Trace("Subscription plugin: Message {0} not handled.", context.MessageName);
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
                                throw new InvalidPluginExecutionException("Delete processing requires a Pre Image for Subscription.");
                            HandleDelete(context, service, tracingService, preImage);
                            break;
                        default:
                            tracingService.Trace("Subscription plugin: Message {0} not handled.", context.MessageName);
                            break;
                    }
                    tracingService.Trace("Subscription plugin: No target entity found in InputParameters.");
                }
            }
            catch (InvalidPluginExecutionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                tracingService?.Trace("Subscription plugin error: {0}", ex.ToString());
                throw new InvalidPluginExecutionException($"An error occurred in Subscription plugin: {ex.Message}", ex);
            }
        }

        private void HandleCreate(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity curSubscription)
        {
            //tracing.Trace("HandleCreate()");
        }

        private void HandleUpdate(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity postImage, Entity preImage)
        {
            tracing.Trace("Subscription::HandleUpdate()");

            if (IsDisabled(context, service, tracing, preImage))
            {
                SubscriptionIsDisabled(context, service, tracing);
            }
            else
            {
                SubscriptionIsEnabled(context, service, tracing);
            }

            if (IsCustomStatusChangedToActive(context, service, tracing, postImage))
            {
                SubscriptionMethods.ActiveSubscriptionId(postImage.Id, service, tracing);
                tracing.Trace("Custom status changed to Active.");
            }
            else
            {
                SubscriptionMethods.DisableSubscriptionId(postImage.Id, service, tracing);
                tracing.Trace("Custom status changed to InActive.");
            }
            //todo: update subscription if isFlag is changed for subscription?
        }

        private void SubscriptionIsDisabled(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing)
        {
            tracing.Trace("DisableSubscription()");

            Entity curSubscription = (Entity)context.InputParameters["Target"];
            curSubscription["boost_actualenddate"] = DateTime.UtcNow;
            tracing.Trace("Set boost_actualenddate to {0}", curSubscription["boost_actualenddate"]);
        }
        private void SubscriptionIsEnabled(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing)
        {
            //todo: reject this action on UI, so no need to handle here
            tracing.Trace("EnableSubscription()");
            Entity curSubscription = (Entity)context.InputParameters["Target"];
            curSubscription["boost_actualenddate"] = null;
            tracing.Trace("Clean boost_actualenddate blank");
        }

        private bool IsDisabled(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity preImage)
        {
            if (preImage == null) throw new ArgumentNullException(nameof(preImage));
            OptionSetValue pre_state = AttributeHelperClass.SafeGetAttribute<OptionSetValue>(preImage, "statecode");
            bool becameInactive = (pre_state == null || pre_state.Value != 1);

            if (becameInactive)
            {
                tracing.Trace("Subscription is now inactive.");
                return true;
            }
            else
            {
                tracing.Trace("Subscription is now active.");
                return false;
            }
        }
        private void HandleDelete(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity preImage)
        {
            tracing.Trace("HandleDelete(): Subscription Deletion is currently not supported!");
        }
        private bool IsCustomStatusChangedToActive(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity postImage)
        {
            if (postImage == null) throw new ArgumentNullException(nameof(postImage));
            bool post_state = AttributeHelperClass.SafeGetAttribute<bool>(postImage, "boost_customstatus");

            if (post_state)
            {
                tracing.Trace("Subscription is changed to Active.");
                return true;
            }
            else
            {
                tracing.Trace("Subscription is changed to InActive.");
                return false;
            }
        }
    }
}
