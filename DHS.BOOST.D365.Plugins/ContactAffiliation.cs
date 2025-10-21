using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DHS.BOOST.D365.Plugins
{
    /// <summary>
    ///This Plugin is used to create Subscription records based on affiliation record create, update.
    ///Based on the organization's default products, create subscriptions for the contact.
    /// </summary>
    public class ContactAffiliation : IPlugin
    {
        private IPluginExecutionContext context;
        private IOrganizationService service;
        private ITracingService tracer;
        private const string TestContactAffiliation = "boost_testcontactaffiliation";
        public void Execute(IServiceProvider serviceProvider)
        {
            var tracing = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            var factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            var orgService = factory.CreateOrganizationService(context.UserId);

            try
            {
                tracing.Trace($"Subscription: Message={context.MessageName}, Stage={context.Stage}, Mode={context.Mode}");

                if (!string.Equals(context.PrimaryEntityName, TestContactAffiliation, StringComparison.OrdinalIgnoreCase))
                {
                    tracing.Trace("PrimaryEntityName is not Contact Affiliation. Exiting.");
                    return;
                }

                var message = context.MessageName.ToLowerInvariant();

                switch (message)
                {
                    case "create":
                        HandleCreate(context, orgService, tracing);
                        break;
                    case "update":
                        HandleUpdate(context, orgService, tracing);
                        break;
                    case "delete":
                        HandleDelete(context, orgService, tracing);
                        break;
                    default:
                        tracing.Trace("Message not handled by this plugin.");
                        break;
                }
            }
            catch (InvalidPluginExecutionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                tracing.Trace($"Subscription plguin failed: {ex}");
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
            // Prefer PostEntityImage (register image name "Image") to get full created values
            Entity postImage = null;
            if (context.PostEntityImages != null && context.PostEntityImages.Contains("Image"))
            {
                postImage = context.PostEntityImages["Image"];
                tracing.Trace("Create: Image found.");
            }
            else if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity target)
            {
                // Target may only contain attributes set during create; use it as a fallback
                postImage = target;
                tracing.Trace("Create: using Target as fallback for created values.");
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

            // TODO: add business logic (audit, downstream sync, etc.)

        }

        private void HandleUpdate(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing)
        {
            // For Update, register both a PreImage ("PreImage") and PostImage ("PostImage") containing the same attributes.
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
                tracing.Trace("Update: PostImage found.");
            }

            // Fallbacks: retrieve full record states if an image is missing and stage allows Retrieve.
            if (preImage == null)
            {
                tracing.Trace("Update: PreImage not supplied; attempting to retrieve prior state is not possible here. Consider registering a PreImage.");
            }
            if (postImage == null)
            {
                // If you registered the step as PostOperation you can retrieve the latest state
                if (context.PostEntityImages == null || !context.PostEntityImages.Contains("PostImage"))
                {
                    tracing.Trace("Update: PostImage not supplied; attempting to Retrieve latest record.");
                    if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity targetRef)
                    {
                        // If Target contains Id we can retrieve the record
                        if (targetRef.Id != Guid.Empty)
                        {
                            postImage = service.Retrieve("account", targetRef.Id, new ColumnSet(true));
                            tracing.Trace("Update: Retrieved latest record for post state.");
                        }
                    }
                    else if (context.OutputParameters != null && context.OutputParameters.Contains("id") && context.OutputParameters["id"] is Guid id)
                    {
                        postImage = service.Retrieve("account", id, new ColumnSet(true));
                    }
                }
            }

            if (preImage == null && postImage == null)
            {
                tracing.Trace("Update: no pre or post image available; nothing to compare.");
                return;
            }

            // Capture the interesting attributes
            var attributeNames = new[] { "boost_name", "boost_organizationid", "boost_contactid" };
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
            }
            else
            {
                tracing.Trace("Update - No changes detected for monitored attributes.");
            }

            // TODO: add business logic for changes (audit, propagate changes, block update, etc.)
            // Call SubscriptionMethods to create a new subscription for this affiliation
            try
            {
                CreateSubscription(service, tracing, postImage);
                tracing.Trace($"Update: Subscription creation process completed.");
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

        private void HandleDelete(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing)
        {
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

            // TODO: archive the values, call external system, prevent deletion, etc.
            // Example to prevent deletion:
            // if (attrs.TryGetValue("new_externalid", out var ext) && !string.IsNullOrEmpty(ext))
            // {
            //     throw new InvalidPluginExecutionException("Accounts with external id cannot be deleted.");
            // }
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

        /// <summary>
        /// Small accessor to avoid repeating the subscription logical name in the plugin code.
        /// </summary>
        internal static class SubscriptionMethodsAccessor
        {
            public const string SubscriptionEntityLogicalName = "boost_subscription"; // change to real logical name
        }

        /// <summary>
        /// Helper methods to create/manage subscription records.
        /// Kept internal and minimal to satisfy plugin runtime requirements.
        /// </summary>

        /// <summary>
        /// Creates a subscription record based on the provided affiliation post image.
        /// Returns the created subscription Id.
        /// Throws InvalidPluginExecutionException for validation failures.
        /// </summary>
        public static Guid CreateSubscription(IOrganizationService service, ITracingService tracing, Entity affiliationPostImage)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (tracing == null) throw new ArgumentNullException(nameof(tracing));
            if (affiliationPostImage == null) throw new InvalidPluginExecutionException("Affiliation post image is required to create a subscription.");

            // Extract values from affiliation post image
            var contactRef = affiliationPostImage.GetAttributeValue<EntityReference>("boost_contactid");
            var orgRef = affiliationPostImage.GetAttributeValue<EntityReference>("boost_organizationid");
            var affiliationName = affiliationPostImage.GetAttributeValue<string>("boost_name");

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

            // Retrieve the Contact record to get the emailaddress1 field
            string emailAddress = null;
            EntityReference emailRef = null;
            try
            {
                tracing.Trace($"CreateSubscription: Retrieving contact {contactRef.LogicalName}({contactRef.Id}) for emailaddress1.");
                var contact = service.Retrieve(contactRef.LogicalName, contactRef.Id, new ColumnSet("emailaddress1"));
                if (contact != null)
                {
                    emailAddress = contact.GetAttributeValue<string>("emailaddress1");
                    tracing.Trace($"CreateSubscription: Retrieved emailaddress1='{emailAddress ?? "<null>"}'.");
                }
            }
            catch (Exception ex)
            {
                tracing.Trace($"CreateSubscription: Failed to retrieve contact record: {ex.Message}");
                throw new InvalidPluginExecutionException($"Failed to retrieve contact record: {ex.Message}", ex);
            }

            if (string.IsNullOrWhiteSpace(emailAddress))
            {
                tracing.Trace("CreateSubscription: emailaddress1 is missing or empty on the contact; cannot create subscription.");
                throw new InvalidPluginExecutionException("Contact emailaddress1 is required to create a subscription.");
            }

            try
            {
                // Query for boost_emailaddress record matching emailAddress and contact
                tracing.Trace($"CreateSubscription: Querying boost_emailaddress where boost_emailaddress = '{emailAddress}' and boost_contactid = {contactRef.Id}.");

                var query = new QueryExpression("boost_emailaddress")
                {
                    ColumnSet = new ColumnSet(true), // retrieve all columns or specify needed columns
                    Criteria = new FilterExpression()
                    {
                        Conditions =
                        {
                            new ConditionExpression("boost_emailaddress", ConditionOperator.Equal, emailAddress),
                            new ConditionExpression("boost_contactid", ConditionOperator.Equal, contactRef.Id)
                        }
                    },
                    TopCount = 1
                };

                var results = service.RetrieveMultiple(query);
                if (results != null && results.Entities != null && results.Entities.Count > 0)
                {
                    var emailEntity = results.Entities[0];
                    emailRef = new EntityReference(emailEntity.LogicalName, emailEntity.Id);
                    tracing.Trace($"CreateSubscription: Found boost_emailaddress record {emailRef.LogicalName}({emailRef.Id}).");
                }
                else
                {
                    tracing.Trace("CreateSubscription: No matching boost_emailaddress record found.");
                }

                // Call CreateSubscriptions, passing the found emailRef (may be null)
                SubscriptionMethods.CreateSubscriptions(affiliationName, contactRef, orgRef, emailRef, service, tracing);
                tracing.Trace("CreateSubscription: CreateSubscriptions returned successfully.");
            }
            catch (Exception ex)
            {
                tracing.Trace($"CreateSubscription: CreateSubscriptions or retrieval threw an exception: {ex}");
                throw new InvalidPluginExecutionException($"Failed to create subscriptions: {ex.Message}", ex);
            }

            // If CreateSubscriptions creates multiple subscriptions, there's no single Guid to return.
            // Return Guid.Empty to indicate that individual created ids are not surfaced here.
            return Guid.Empty;
        }

        // Note: The CreateSubscriptions method is expected to exist elsewhere in the codebase with the provided signature.
        // This file only demonstrates calling it with a prepared contact reference and a products list.
    }

}