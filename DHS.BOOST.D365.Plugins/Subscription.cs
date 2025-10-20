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
    public class Subscription : IPlugin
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
            var attrs = CaptureAttributes(postImage, new[] { "boost_name", "boost_orgnizationid", "boost_contactid" });
            tracing.Trace($"Create - captured attributes: {FormatDictionary(attrs)}");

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
            var attributeNames = new[] { "boost_name", "boost_orgnizationid", "boost_contactid" };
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
                    preImage = service.Retrieve(targetRef.LogicalName, targetRef.Id, new ColumnSet("boost_name", "boost_contactid", "boost_orgnizationid"));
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

            var attrs = CaptureAttributes(preImage, new[] { "name", "accountnumber", "telephone1", "createdon", "new_externalid" });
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


     
    }
}