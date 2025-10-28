using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.ConstrainedExecution;

namespace DHS.BOOST.D365.Plugins
{

    //Current supports:
    //1. Creation: create subscriptions for all email addresses of the contact for the organization.

    //Work in progress:
    //1. Update: if statecode changed to inactive, disable all subscriptions for the contact and the organization but not other organizations.

    //Not supported yet:
    //1. Deletion: no action currently taken on deletion of affiliation.
    //2. Update: no action currently taken if organization or contact changed - could be added later.

    public class ContactAffiliation : IPlugin
    {
        private const string ContactAffiliationEntityName = "boost_contactaffiliation";
        public void Execute(IServiceProvider serviceProvider)
        {
            var tracer = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            var factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            var orgService = factory.CreateOrganizationService(context.UserId);

            try
            {
                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
                {
                    if (!string.Equals(context.PrimaryEntityName, ContactAffiliationEntityName, StringComparison.OrdinalIgnoreCase))
                    {
                        return;//ignore if it is not affiliation
                    }

                    tracer.Trace($"Subscription: Message={context.MessageName}, Stage={context.Stage}, Mode={context.Mode}");
                    var message = context.MessageName.ToLowerInvariant();

                    switch (message)
                    {
                        case "create":
                            HandleCreate(context, orgService, tracer);
                            break;
                        case "update":
                            HandleUpdate(context, orgService, tracer);
                            break;
                        case "delete":
                            HandleDelete(context, orgService, tracer);
                            break;
                        default:
                            tracer.Trace("Message not handled by this plugin.");
                            break;
                    }
                }
                else if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference targetRef)
                {
                    switch (context.MessageName)
                    {
                        case "delete":
                            HandleDelete(context, orgService, tracer);
                            break;
                        default:
                            tracer.Trace("Contact plugin: Message {0} not handled.", context.MessageName);
                            break;
                    }
                }
            }
            catch (InvalidPluginExecutionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                tracer.Trace($"Subscription plguin failed: {ex}");
                throw new InvalidPluginExecutionException($"Subscription plguin error: {ex.Message}", ex);
            }
        }

        /*
         PSEUDOCODE / PLAN (detailed):
         - In HandleCreate we have access to a PostEntityImage (or Target fallback) representing the created affiliation.
         - Extract the relevant lookup attributes from the post image:
             - boost_contactid (EntityReference)
             - boost_organizationid (EntityReference)
             - boost_name (string)
         - Validate that required references exist (e.g., contact lookup).
         - Retrieve the Contact record using the contactRef with ColumnSet("emailaddress1").
         - Extract the `emailaddress1` string from the retrieved Contact entity.
         - Validate the email string (non-null/non-empty) if business logic requires it.
         - Build a new subscription Entity with logical name from SubscriptionMethodsAccessor.SubscriptionEntityLogicalName.
         - Populate subscription attributes:
             - set a name (prefer derived from affiliation boost_name or contact name)
             - set lookups to contact and organization using the EntityReference values (no re-retrieve required)
         - Call SubscriptionMethods.CreateSubscription to perform the create operation (this method will call service.Create and return the id).
         - Trace the created subscription id and handle exceptions by tracing and rethrowing as InvalidPluginExecutionException where appropriate.
         - Implement SubscriptionMethods.CreateSubscription as a helper that:
             - accepts IOrganizationService, ITracingService, and the post image (or explicit attribute values)
             - validates inputs, constructs Entity, sets attributes, calls service.Create, and returns the created Guid.
         - Keep behavior minimal and safe: do not throw for missing optional values; only fail when mandatory lookup (contact) is missing.
         - All new helper code placed inside this file as an internal static class to avoid external dependencies.
        */

        private void HandleCreate(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing)
        {
            tracing.Trace("HandleCreate()");
            Entity postImage = null;
            if (context.PostEntityImages != null && context.PostEntityImages.Contains("Image"))
            {
                postImage = context.PostEntityImages["Image"];
                tracing.Trace("Create: Image found.");
            }
            else if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity target)
            {
                postImage = target;
            }

            if (postImage == null)
            {
                tracing.Trace("Create: no post image or target provided; nothing to do.");
                return;
            }

            // attributes to capture
            var attrs = CaptureAttributes(postImage, new[] { "boost_name", "boost_organizationid", "boost_contactid" });
            tracing.Trace($"Create - captured attributes: {FormatDictionary(attrs)}");

            // Call SubscriptionMethods to create a new subscription for this affiliation
            try
            {
                CreateSubscription(service, tracing, postImage);
                tracing.Trace($"Create: Subscription creation process completed.");
            }
            catch (InvalidPluginExecutionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                tracing.Trace($"Create: failed to create subscription: {ex}");
                throw new InvalidPluginExecutionException($"Failed to create subscription: {ex.Message}", ex);
            }
        }

        //work in progress: disable ContactAffiliation subscriptions on statecode change to inactive
        private void HandleUpdate(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing)
        {
            /* PSEUDOCODE / DETAILED PLAN
               - Trace entry.
               - Populate preImage and postImage from context (existing logic).
               - If PostImage not supplied, attempt to Retrieve the latest record using the plugin's entity logical name constant.
               - If neither preImage nor postImage available -> trace and return.
               - Define attributeNames to capture: boost_name, boost_organizationid, boost_contactid, statecode, statuscode.
               - Capture 'before' and 'after' dictionaries using CaptureAttributes.
               - Trace before and after dictionaries.
               - Determine changes via GetChanges(before, after).
               - If changes contains 'statecode':
                   - For 'statecode': if new value indicates inactive (OptionSetValue -> "1") then:
                       - Determine affiliationId (prefer postImage.Id, then preImage.Id, then InputParameters Target Entity.Id, then OutputParameters id).
                       - If affiliationId found and not empty, call SubscriptionMethods.DisableSubscription(affiliationId, service, tracing) inside try/catch and trace result.
                   - (Optional) For statuscode: if changed and new status suggests a disabled state, call same disable logic. Here we treat any change in statuscode as a trigger to call DisableSubscription as well.
               - Continue with existing CreateSubscription call (as previous logic did).
               - All external calls wrapped in try/catch with tracing; rethrow InvalidPluginExecutionException where appropriate.
            */

            tracing.Trace("HandleUpdate()");
            Entity preImage = null;
            Entity postImage = null;

            if (context.PreEntityImages != null && context.PreEntityImages.Contains("Image"))
            {
                preImage = context.PreEntityImages["Image"];
                tracing.Trace("Update: PreImage found.");
            }

            if (context.PostEntityImages != null && context.PostEntityImages.Contains("Image"))
            {
                postImage = context.PostEntityImages["Image"];
                //tracing.Trace("Update: PostImage found.");
            }

            // Fallbacks: retrieve full record states if an image is missing and stage allows Retrieve.
            if (preImage == null)
            {
                throw new InvalidPluginExecutionException("Update processing requires a Pre Image for Contact Affiliation.");
                //tracing.Trace("Update: PreImage not supplied; attempting to retrieve prior state is not possible here. Consider registering a PreImage.");
            }
            if (postImage == null)
            {
                // If you registered the step as PostOperation you can retrieve the latest value
                if (context.PostEntityImages == null || !context.PostEntityImages.Contains("PoImage"))
                {
                    tracing.Trace("Update: PostImage not supplied; attempting to Retrieve latest record.");
                    if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity targetRef)
                    {
                        // If Target contains Id we can retrieve the record
                        if (targetRef.Id != Guid.Empty)
                        {
                            postImage = service.Retrieve(ContactAffiliationEntityName, targetRef.Id, new ColumnSet(true));
                            tracing.Trace("Update: Retrieved latest record for post state.");
                        }
                    }
                    else if (context.OutputParameters != null && context.OutputParameters.Contains("id") && context.OutputParameters["id"] is Guid id)
                    {
                        postImage = service.Retrieve(ContactAffiliationEntityName, id, new ColumnSet(true));
                        tracing.Trace("Update: Retrieved latest record for post state via OutputParameters.");
                    }
                }
            }

            if (preImage == null && postImage == null)
            {
                tracing.Trace("Update: no pre or post image available; nothing to compare.");
                return;
            }

            // Capture the interesting attributes 
            var attributeNames = new[] { "boost_name", "boost_organizationid", "boost_contactid", "statecode", "statuscode" };
            var before = preImage != null ? CaptureAttributes(preImage, attributeNames) : null;
            var after = postImage != null ? CaptureAttributes(postImage, attributeNames) : null;

            tracing.Trace($"Update - Before: {FormatDictionary(before)}");
            tracing.Trace($"Update - After: {FormatDictionary(after)}");

            // Example: determine changed fields
            var changes = GetChanges(before, after);
            if (changes.Any())
            {
                tracing.Trace("Update - Changed fields:");
                foreach (var kv in changes)
                {
                    tracing.Trace($"  {kv.Key}: '{kv.Value.before}' => '{kv.Value.after}'");
                }

                // Check for statecode or statuscode changes to disable subscriptions
                if (changes.ContainsKey("statecode"))
                {
                    var afterState = changes["statecode"].after;
                    // statecode OptionSetValue.ToString() yields numeric value string; active = "0", inactive = "1"
                    if (!string.IsNullOrEmpty(afterState) && afterState.Trim() == "1")
                    {
                        tracing.Trace("Update: statecode changed to inactive (1) for Contact Affiliation. Will attempt to disable related subscriptions.");
                        //get contact reference from post or pre image
                        EntityReference contactRef = postImage?.GetAttributeValue<EntityReference>("boost_contactid") ?? preImage?.GetAttributeValue<EntityReference>("boost_contactid");
                        SubscriptionMethods.DisableContactAddress(contactRef, service, tracing);
                        tracing.Trace("Update - Completed Status change.");
                        return;
                    }
                }

                //todo: other fields changes
                //compare specific fields if needed, e.g. organization or contact changed
                //Call SubscriptionMethods to create a new subscription and disable old ones for this org changes
            }
            else
            {
                tracing.Trace("Update - No changes detected for monitored attributes.");
            }
        }
        
        private void HandleDelete(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing)
        {
            tracing.Trace("HandleDelete(): current is not supported.");

            /*
            // TODO: Handle Delete message: not fully implemented, just captures pre-deletion values.
            // Delete should be registered in PreOperation and supply a PreImage named "PreDeletionImage"
            if (!(context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference targetRef))
            {
                tracing.Trace("Delete: Target not an EntityReference - exiting.");
                return;
            }

            Entity preImage = null;
            if (context.PreEntityImages != null && context.PreEntityImages.Contains("Image"))
            {
                preImage = context.PreEntityImages["Image"];
                tracing.Trace("Delete: PreDeletionImage found.");
            }
            else
            {
                // Fallback: try retrieve the record before it's deleted (may or may not be allowed depending on stage)
                try
                {
                    tracing.Trace("Delete: PreDeletionImage not supplied; attempting Retrieve before delete.");
                    preImage = service.Retrieve(targetRef.LogicalName, targetRef.Id, new ColumnSet("boost_name", "boost_contactid", "boost_organizationid"));
                    tracing.Trace("Delete: Retrieved record prior to deletion.");
                }
                catch (Exception ex)
                {
                    tracing.Trace($"Delete: failed to retrieve record prior to deletion: {ex.Message}");
                }
            }

            if (preImage == null)
            {
                tracing.Trace("Delete: no pre-values available.");
                return;
            }

            var attrs = CaptureAttributes(preImage, new[] { "boost_name", "boost_organizationid", "boost_contactid" });
            tracing.Trace($"Delete - PreOperation values for account {targetRef.Id}: {FormatDictionary(attrs)}");

            //ZZZ: find active subscriptions related to this affiliation and disable them by Org and Contactid
            //SubscriptionMethods.DisableSubscription(targetRef.Id, service, tracing);
            */
        }

        private IDictionary<string, string> CaptureAttributes(Entity e, IEnumerable<string> attributeNames)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (e == null) return result;

            foreach (var name in attributeNames)
            {
                if (e.Contains(name))
                {
                    var val = e[name];
                    result[name] = ConvertAttributeToString(val);
                }
                else
                {
                    result[name] = null;
                }
            }

            return result;
        }

        private static string ConvertAttributeToString(object val)
        {
            if (val == null) return null;
            switch (val)
            {
                case OptionSetValue osv:
                    return osv.Value.ToString();
                case EntityReference er:
                    return $"{er.LogicalName} ({er.Id})";
                case Money m:
                    return m.Value.ToString("G");
                case DateTime dt:
                    return dt.ToString("o");
                default:
                    return val.ToString();
            }
        }

        private static string FormatDictionary(IDictionary<string, string> dict)
        {
            if (dict == null) return "<null>";
            return string.Join(", ", dict.Select(kv => $"{kv.Key}='{kv.Value ?? "<null>"}'"));
        }

        private static IDictionary<string, (string before, string after)> GetChanges(IDictionary<string, string> before, IDictionary<string, string> after)
        {
            var changes = new Dictionary<string, (string before, string after)>(StringComparer.OrdinalIgnoreCase);
            if (before == null && after == null) return changes;

            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (before != null) foreach (var k in before.Keys) keys.Add(k);
            if (after != null) foreach (var k in after.Keys) keys.Add(k);

            foreach (var key in keys)
            {
                // ensure local variables are always definitely assigned
                string b = null;
                string a = null;

                if (before != null)
                {
                    before.TryGetValue(key, out b);
                }

                if (after != null)
                {
                    after.TryGetValue(key, out a);
                }

                if (!string.Equals(b, a, StringComparison.Ordinal))
                {
                    changes[key] = (b, a);
                }
            }

            return changes;
        }

        /* PSEUDOCODE / PLAN (detailed for CreateSubscription change):
           - Validate inputs (service, tracing, affiliationPostImage).
           - Extract contactRef, orgRef, affiliationName from affiliationPostImage.
           - Validate required lookups (contactRef and orgRef).
           - Call SubscriptionMethods.CreateSubscriptions(affiliationName, emailRefForCall, orgRef, service, tracing)
        */
        public void CreateSubscription(IOrganizationService service, ITracingService tracing, Entity affiliationPostImage)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (tracing == null) throw new ArgumentNullException(nameof(tracing));
            if (affiliationPostImage == null) throw new InvalidPluginExecutionException("Affiliation post image is required to create a subscription.");
            
            tracing.Trace("CreateSubscription()");

            // Extract values from affiliation post image
            var contactRef = affiliationPostImage.GetAttributeValue<EntityReference>("boost_contactid");
            var orgRef = affiliationPostImage.GetAttributeValue<EntityReference>("boost_organizationid");
            var affiliationName = affiliationPostImage.GetAttributeValue<string>("boost_name");
            var startDate= affiliationPostImage.GetAttributeValue<DateTime>("boost_startdate");
            var endDate = affiliationPostImage.GetAttributeValue<DateTime>("boost_enddate");

            if (contactRef == null || contactRef.Id == Guid.Empty)
            {
                tracing.Trace("CreateSubscription: contact lookup (boost_contactid) is missing; cannot create subscription.");
                throw new InvalidPluginExecutionException("Contact is required to create a subscription.");
            }
            if (orgRef == null || orgRef.Id == Guid.Empty)
            {
                tracing.Trace("CreateSubscription: Organization lookup (boost_organizationid) is missing; cannot create subscription.");
                throw new InvalidPluginExecutionException("Organization is required to create a subscription.");
            }

            try
            {
                //todo: handle start/end date nulls in SubscriptionMethods
                if (startDate==null||startDate==DateTime.MinValue)
                {
                    startDate = DateTime.UtcNow;
                    tracing.Trace($"CreateSubscription: start date not provided; defaulting to UtcNow: {startDate:o}");
                }
                if (endDate == null || endDate == DateTime.MinValue)
                {
                    endDate = DateTime.UtcNow;
                    tracing.Trace($"CreateSubscription: End date not provided; defaulting to UtcNow: {endDate:o}");
                }
                SubscriptionMethods.CreateSubscriptions(affiliationName, contactRef, orgRef, startDate, endDate, service, tracing);
                tracing.Trace($"CreateSubscription: Created subscription for email record {contactRef.Id} (entity: {contactRef.LogicalName}).");
            }
            catch (Exception ex)
            {
                // Continue processing remaining email records but trace the error.
                tracing.Trace($"CreateSubscription: failed to create subscription for email {contactRef.Id}: {ex.Message}");
            }

            tracing.Trace("CreateSubscription: Completed processing for all email addresses.");
            return;
        }
    }
}