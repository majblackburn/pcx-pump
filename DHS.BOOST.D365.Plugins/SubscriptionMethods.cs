using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DHS.BOOST.D365.Plugins
{
    /// <summary>
    /// Provides subscription creation helper methods.
    /// </summary>
    public class SubscriptionMethods
    {
        // Entity and attribute names
        private const string ProductEntityName = "boost_product";
        private const string ProductIdAttribute = "boost_productid";

        private const string SubscriptionEntityName = "boost_subscription";
        private const string SubscriptionProductField = "boost_productid";
        private const string SubscriptionContactField = "boost_contactid";
        private const string SubscriptionAddressField = "boost_emailaddressid";
        private const string SubscriptionActualEndField = "boost_expectedenddate";
        private const string SubscriptionStartDateField = "boost_startdate";


        public static void CreateSubscriptions(string traceName, EntityReference contactOrAddressRef, 
            EntityReference orgRef,
            EntityReference emailRef, IOrganizationService orgService, ITracingService tracing)
        {

            if (contactOrAddressRef == null) throw new ArgumentNullException(nameof(contactOrAddressRef));
            if (orgRef == null) throw new ArgumentNullException(nameof(orgRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));

            tracing.Trace("Creating subscriptions:  " + SubscriptionEntityName);

            var products = GetOrgDefaultProducts(orgRef, orgService, tracing);
            tracing.Trace($"Retreived total products: {products.Count()}");

            foreach (var product in products)
            {
                var subscription = new Entity(SubscriptionEntityName);
                subscription[SubscriptionProductField] = product.ToEntityReference();

                if (contactOrAddressRef.LogicalName == "contact")
                {
                    subscription[SubscriptionContactField] = contactOrAddressRef;
                }
                if (emailRef.LogicalName == "boost_emailaddress")
                {
                    subscription[SubscriptionAddressField] = emailRef;
                }

                // Optional: set start date
                //subscription[SubscriptionStartDateField] = DateTime.UtcNow;//todo:How to setup start date? and End date?


                // Optional: set start date
                subscription[SubscriptionStartDateField] = DateTime.UtcNow;

                orgService.Create(subscription);
                tracing.Trace($"Created subscription for product {product.Id} for {traceName}");
            }
        }

        /// Returns product Entities that are default for the organization.
        /// TODO: Return a static list for now; In future this will be driven by organization attributes.
        public static IEnumerable<Entity> GetOrgDefaultProducts(EntityReference organizationRef, IOrganizationService orgService, ITracingService tracing)
        {
            if (organizationRef == null) throw new ArgumentNullException(nameof(organizationRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));

            //set up a static list of default products for now
            var defaultProductIds = new List<Guid>
            {
                
                new Guid("a93510d2-e8ad-f011-bbd3-6045bd03ade1"),//pcx list example
                new Guid("2fec06b2-e8ad-f011-bbd2-00224804f0c4")
                
                //new Guid("e62f54d1-22a9-f011-bbd3-001dd8096189"), // dhs examples.TODO with linked attributes
                //new Guid("e731bc84-20a9-f011-bbd3-001dd8069576"),
                //new Guid("33333333-3333-3333-3333-333333333333")
            };

            // Convert GUIDs to Entity instances representing the products.
            var productEntities = defaultProductIds
                .Select(id =>
                {
                    var e = new Entity(ProductEntityName) { Id = id };
                    e[ProductIdAttribute] = id;
                    return e;
                })
                .ToList();

            return productEntities;
        }


        /// Given a Contact or Address EntityReference, finds all related subscriptions and deactivate them.
        public static void DisableContactAddress(EntityReference contactOrAddressRef, IOrganizationService orgService, ITracingService tracing)
        {
            if (contactOrAddressRef == null) throw new ArgumentNullException(nameof(contactOrAddressRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));
            tracing.Trace("Disabling subscriptions for: " + contactOrAddressRef.LogicalName + " Id: " + contactOrAddressRef.Id);
            //todo: question: how about default products changing over time? should we handle that here?

            var qe = new QueryExpression(SubscriptionEntityName)
            {
                ColumnSet = new ColumnSet(true),
                Criteria = new FilterExpression()
            };

            if (contactOrAddressRef.LogicalName == "contact")
            {
                qe.Criteria.AddCondition(SubscriptionContactField, ConditionOperator.Equal, contactOrAddressRef.Id);
            }
            else
            {
                qe.Criteria.AddCondition(SubscriptionAddressField, ConditionOperator.Equal, contactOrAddressRef.Id);
            }

            var subs = orgService.RetrieveMultiple(qe).Entities;
            foreach (var sub in subs)
            {
                DisableSubscription(sub.Id, orgService,tracing);
            }
        }
      
        
        /// <summary>
        /// Deactivates a subscription by setting actual end date and transitioning state/status to inactive.
        /// </summary>
        public static void DisableSubscription(Guid subscriptionId, IOrganizationService orgService, ITracingService tracing)
        {
            if (subscriptionId == Guid.Empty) throw new ArgumentNullException(nameof(subscriptionId));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));

            // todo:question: Set actual end date??
            var toUpdate = new Entity(SubscriptionEntityName) { Id = subscriptionId };
            toUpdate[SubscriptionActualEndField] = DateTime.UtcNow;
            orgService.Update(toUpdate);

            // Try to set state to Inactive
            try
            {
                var setState = new Microsoft.Crm.Sdk.Messages.SetStateRequest
                {
                    EntityMoniker = new EntityReference(SubscriptionEntityName, subscriptionId),
                    State = new OptionSetValue(1), // Inactive
                    Status = new OptionSetValue(2) // status reason
                };
                orgService.Execute(setState);
            }
            catch (Exception)
            {
                // Fallback: update statecode/statuscode fields directly
                var stateUpdate = new Entity(SubscriptionEntityName) { Id = subscriptionId };
                stateUpdate["statecode"] = new OptionSetValue(1);
                stateUpdate["statuscode"] = new OptionSetValue(2);
                orgService.Update(stateUpdate);
            }
        }

        // Pseudocode / Plan:
        // 1. Validate input parameters: entityRef != null, orgService != null.
        // 2. Determine which subscription lookup field to use based on entityRef.LogicalName:
        //      - "contact" => SubscriptionContactField
        //      - "boost_emailaddress" => SubscriptionAddressField
        //      - "boost_product" => SubscriptionProductField
        //      - otherwise throw ArgumentException.
        // 3. Build a QueryExpression for the subscription entity:
        //      - Set TopCount = 1 to short-circuit when a match is found.
        //      - Use ColumnSet with a single column (e.g., "boost_subscriptionid") or ColumnSet(false).
        //      - Add condition: chosenLookupField == entityRef.Id
        //      - Add condition: statecode == 0 (Active)
        // 4. Execute RetrieveMultiple and check if any entities returned.
        // 5. Trace relevant info and return true if any active subscription found, else false.
        // 6. Keep method static and thread-safe; do not modify records.
        //
        // Implementation details:
        // - Use ConditionOperator.Equal for lookup match and for statecode match.
        // - Use try/catch only for tracing/logging if desired; otherwise let exceptions bubble for caller to handle.

        public static bool HasActiveSubscription(EntityReference entityRef, IOrganizationService orgService, ITracingService tracing)
        {
            if (entityRef == null) throw new ArgumentNullException(nameof(entityRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));
            if (tracing == null) tracing = new NullTracingService(); // local fallback if needed (optional)

            tracing.Trace($"Checking for active subscription for {entityRef.LogicalName} Id: {entityRef.Id}");

            string lookupField;
            switch (entityRef.LogicalName)
            {
                case "contact":
                    lookupField = SubscriptionContactField;
                    break;
                case "boost_emailaddress":
                    lookupField = SubscriptionAddressField;
                    break;
                case ProductEntityName: // "boost_product"
                    lookupField = SubscriptionProductField;
                    break;
                default:
                    throw new ArgumentException($"Unsupported entity type: {entityRef.LogicalName}", nameof(entityRef));
            }

            var qe = new QueryExpression(SubscriptionEntityName)
            {
                ColumnSet = new ColumnSet(SubscriptionProductField), // minimal column set; used only to detect existence
                TopCount = 1,
                Criteria = new FilterExpression()
            };

            qe.Criteria.AddCondition(lookupField, ConditionOperator.Equal, entityRef.Id);
            // statecode 0 = Active
            qe.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);

            var results = orgService.RetrieveMultiple(qe);

            var exists = results != null && results.Entities != null && results.Entities.Count > 0;

            tracing.Trace($"Active subscription exists: {exists} for {entityRef.LogicalName} Id: {entityRef.Id}");

            return exists;
        }

        // Plan / Pseudocode:
        // 1. Validate inputs: entityRef and orgService must not be null. Use NullTracingService fallback if tracing is null.
        // 2. Map entityRef.LogicalName to the subscription lookup field:
        //      - "contact" => SubscriptionContactField
        //      - "boost_emailaddress" => SubscriptionAddressField
        //      - ProductEntityName ("boost_product") => SubscriptionProductField
        //      - otherwise throw ArgumentException.
        // 3. Build a QueryExpression against SubscriptionEntityName:
        //      - ColumnSet = ColumnSet(true) (or minimal set) to return subscription entities.
        //      - Add criteria: lookupField == entityRef.Id AND statecode == 0 (Active).
        //      - Use PagingInfo to retrieve all pages (Count = 5000, iterate while MoreRecords).
        // 4. Execute RetrieveMultiple in a loop collecting all returned Entity records.
        // 5. Trace the number of records found and return the list as IEnumerable<Entity>.
        // 6. Do not modify any records; just retrieve and return them.

        /// <summary>
        /// Retrieves all active subscription records related to the provided EntityReference.
        /// Supported logical names: "contact", "boost_emailaddress", "boost_product".
        /// </summary>
        public static IEnumerable<Entity> GetActiveSubscriptions(EntityReference entityRef, IOrganizationService orgService, ITracingService tracing)
        {
            if (entityRef == null) throw new ArgumentNullException(nameof(entityRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));
            if (tracing == null) tracing = new NullTracingService();

            tracing.Trace($"Retrieving active subscriptions for {entityRef.LogicalName} Id: {entityRef.Id}");

            string lookupField;
            switch (entityRef.LogicalName)
            {
                case "contact":
                    lookupField = SubscriptionContactField;
                    break;
                case "boost_emailaddress":
                    lookupField = SubscriptionAddressField;
                    break;
                case ProductEntityName: // "boost_product"
                    lookupField = SubscriptionProductField;
                    break;
                default:
                    throw new ArgumentException($"Unsupported entity type: {entityRef.LogicalName}", nameof(entityRef));
            }

            var results = new List<Entity>();

            var qe = new QueryExpression(SubscriptionEntityName)
            {
                ColumnSet = new ColumnSet(true),
                Criteria = new FilterExpression(),
                PageInfo = new PagingInfo
                {
                    PageNumber = 1,
                    Count = 5000
                }
            };

            qe.Criteria.AddCondition(lookupField, ConditionOperator.Equal, entityRef.Id);
            // statecode 0 = Active
            qe.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);

            EntityCollection page;
            do
            {
                page = orgService.RetrieveMultiple(qe);
                if (page?.Entities != null && page.Entities.Count > 0)
                {
                    results.AddRange(page.Entities);
                }

                if (page != null && page.MoreRecords)
                {
                    qe.PageInfo.PageNumber++;
                    qe.PageInfo.PagingCookie = page.PagingCookie;
                }
                else
                {
                    break;
                }
            } while (true);

            tracing.Trace($"Found {results.Count} active subscriptions for {entityRef.LogicalName} Id: {entityRef.Id}");
            return results;
        }

        // Minimal no-op tracing fallback to avoid null checks when tracing not provided.
        // This small helper class is private to this file and safe to include here.
        // If your project already provides a tracing fallback, remove this class.
        private class NullTracingService : ITracingService
        {
            public void Trace(string format, params object[] args) { /* no-op */ }
        }

        // Pseudocode / Plan (detailed):
        // 1. Add two overloads:
        //      a) DisableSubscriptions(IEnumerable<Entity> subscriptions, IOrganizationService orgService, ITracingService tracing)
        //         - Validate arguments: subscriptions != null, orgService != null.
        //         - Use NullTracingService fallback if tracing == null.
        //         - Convert subscriptions to a list to allow counting and multiple enumeration.
        //         - If list empty: trace and return.
        //         - Iterate through the list:
        //             - If entity is null or entity.Id == Guid.Empty: trace a skip and continue.
        //             - Call DisableSubscription(entity.Id, orgService, tracing).
        //         - Trace completion and number processed/ skipped.
        //      b) DisableSubscriptions(EntityReference entityRef, IOrganizationService orgService, ITracingService tracing)
        //         - Validate arguments: entityRef != null, orgService != null.
        //         - Use NullTracingService fallback if tracing == null.
        //         - Call GetActiveSubscriptions(entityRef, orgService, tracing) to retrieve active subs.
        //         - Call the first overload with the resulting list.
        // 2. Keep methods static, thread-safe, and do not modify DisableSubscription behavior.
        // 3. Allow exceptions to bubble; trace key moments for diagnostics.
        // 4. Keep signatures consistent with existing style and use existing NullTracingService as fallback.

        public static void DisableSubscriptions(IEnumerable<Entity> subscriptions, IOrganizationService orgService, ITracingService tracing)
        {
            if (subscriptions == null) throw new ArgumentNullException(nameof(subscriptions));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));
            if (tracing == null) tracing = new NullTracingService();

            var list = subscriptions as IList<Entity> ?? subscriptions.ToList();
            tracing.Trace($"DisableSubscriptions called with {list.Count} items.");

            if (list.Count == 0)
            {
                tracing.Trace("No subscriptions to disable. Exiting.");
                return;
            }

            var processed = 0;
            var skipped = 0;

            foreach (var sub in list)
            {
                if (sub == null)
                {
                    tracing.Trace("Skipping null subscription entity.");
                    skipped++;
                    continue;
                }

                if (sub.Id == Guid.Empty)
                {
                    // If the caller provided entities without Ids, try to extract id from attribute 'boost_subscriptionid' if present.
                    if (sub.Contains("boost_subscriptionid") && sub["boost_subscriptionid"] is Guid guidFromAttr && guidFromAttr != Guid.Empty)
                    {
                        try
                        {
                            DisableSubscription(guidFromAttr, orgService, tracing);
                            processed++;
                        }
                        catch (Exception ex)
                        {
                            tracing.Trace($"Error disabling subscription {guidFromAttr}: {ex.Message}");
                            throw;
                        }
                    }
                    else
                    {
                        tracing.Trace("Skipping subscription with empty Id.");
                        skipped++;
                    }

                    continue;
                }

                try
                {
                    DisableSubscription(sub.Id, orgService, tracing);
                    processed++;
                }
                catch (Exception ex)
                {
                    tracing.Trace($"Error disabling subscription {sub.Id}: {ex.Message}");
                    throw;
                }
            }

            tracing.Trace($"DisableSubscriptions completed. Processed: {processed}, Skipped: {skipped}.");
        }

        public static void DisableSubscriptions(EntityReference entityRef, IOrganizationService orgService, ITracingService tracing)
        {
            if (entityRef == null) throw new ArgumentNullException(nameof(entityRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));
            if (tracing == null) tracing = new NullTracingService();

            tracing.Trace($"DisableSubscriptions called for {entityRef.LogicalName} Id: {entityRef.Id}");

            // Retrieve active subscriptions related to the provided entity reference.
            var activeSubs = GetActiveSubscriptions(entityRef, orgService, tracing);

            // Call the IEnumerable<Entity> overload to perform disabling.
            DisableSubscriptions(activeSubs, orgService, tracing);
        }

        public static void OnStatusChange(Entity curEntity, Entity preEntity, IOrganizationService service, ITracingService tracing)
        {
            // After loading Pre and Post images:
            OptionSetValue pre_state = SafeGetAttribute<OptionSetValue>(preEntity, "statecode");
            OptionSetValue post_state = SafeGetAttribute<OptionSetValue>(curEntity, "statecode");

            // Determine if contact was changed to Inactive (deactivated)
            bool becameInactive = post_state != null && post_state.Value == 1 && (pre_state == null || pre_state.Value != 1);

            string nameField;
            if (becameInactive)
            {

                switch (curEntity.LogicalName)
                {
                    case "contact":
                        nameField = SafeGetAttribute<string>(curEntity, "fullname");
                        break;
                    case "boost_emailaddress":
                        nameField = SafeGetAttribute<string>(curEntity, "boost_name");
                        break;
                    case ProductEntityName: // "boost_product"
                        nameField = SafeGetAttribute<string>(curEntity, "boost_name");
                        break;
                    default:
                        throw new ArgumentException($"Unsupported entity type: {curEntity.LogicalName}", nameof(curEntity));
                }
                tracing.Trace($"{curEntity.LogicalName}: {nameField} was deactivated (statecode changed to Inactive).");

                //get related list of subscriptions and deactivate them
                IEnumerable<Entity> activeSubscriptions = SubscriptionMethods.GetActiveSubscriptions(new EntityReference(curEntity.LogicalName, curEntity.Id), service, tracing);
                SubscriptionMethods.DisableSubscriptions(activeSubscriptions, service, tracing);
            }
            // Determine if contact was changed to Active
            bool becameActive = pre_state != null && pre_state.Value == 1 && (post_state == null || post_state.Value != 1);
            if (becameActive)
            {
                //todo: recreate?

                //string fullname = SafeGetAttribute<string>(thisContact, "fullname");
                //tracer.Trace($"Contact {fullname} was activated (statecode changed to Active).");

                //// create new subscriptions for this Contact
                //EntityReference orgRef = SafeGetAttribute<EntityReference>(thisContact, "boost_orginazationid");
                //EntityReference emailRef = SafeGetAttribute<EntityReference>(thisContact, "boost_emailaddressid");
                //SubscriptionMethods.CreateSubscriptions(fullname, new EntityReference("contact", thisContact.Id), orgRef, emailRef, service, tracer);
            }
        }
        // Given attribute value for an entity record
        private static T SafeGetAttribute<T>(Entity e, string field)
        {
            return e.Contains(field) ? e.GetAttributeValue<T>(field) : default(T);
        }
    }
}
