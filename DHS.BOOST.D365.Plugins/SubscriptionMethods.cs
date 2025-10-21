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
        private const string SubscriptionCustomerField = "boost_customerid";

        /// Creates subscription records for all default products for the organization
        public static void CreateSubscriptions(string traceName, EntityReference contactOrAddressRef, 
            EntityReference orgRef, IOrganizationService orgService, ITracingService tracing)
        {
            // Pseudocode / Plan (detailed):
            // 1. Validate inputs: contactOrAddressRef, orgRef, orgService not null.
            // 2. If contactOrAddressRef.LogicalName == "contact":
            //      - Query active boost_emailaddress records where boost_contactid == contact.Id
            //      - Save as emailList (could be empty)
            // 3. Else if contactOrAddressRef.LogicalName == "boost_emailaddress":
            //      - Retrieve this boost_emailaddress record to get its boost_contactid (contactRef)
            //      - If contactRef missing, trace and abort / return
            // 4. Query active subscriptions where boost_customerid == orgRef.Id and statecode == 0
            //      - These are the organization's active subscriptions from which to derive products
            // 5. For each org subscription:
            //      - Extract productRef = subscription[boost_productid] (EntityReference)
            //      - If contactOrAddressRef is a contact:
            //           - If emailList has items: for each email in emailList create a new subscription:
            //                - set boost_customerid = contactRef
            //                - set boost_contactid = contactRef
            //                - set boost_emailaddressid = emailEntity.ToEntityReference()
            //                - set boost_productid = productRef
            //                - set boost_startdate = DateTime.UtcNow
            //           - If emailList empty: ignore.add trace log
            //      - If contactOrAddressRef is boost_emailaddress:
            //           - create a single subscription:
            //                - set boost_customerid = retrieved contactRef (from step 3)
            //                - set boost_contactid = retrieved contactRef
            //                - set boost_emailaddressid = contactOrAddressRef
            //                - set boost_productid = productRef
            //                - set boost_startdate = DateTime.UtcNow
            // 6. Create each subscription record via orgService.Create and trace successes.
            //
            // Notes:
            // - Do not modify organization subscription records.
            // - If required attributes are missing (product refs, contact refs), trace and skip creating that subscription.
            // - Keep behavior consistent with existing tracing style.

            if (contactOrAddressRef == null) throw new ArgumentNullException(nameof(contactOrAddressRef));
            if (orgRef == null) throw new ArgumentNullException(nameof(orgRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));
            if (tracing == null) tracing = new NullTracingService();

            tracing.Trace("Creating subscriptions (derived from org subscriptions):  " + SubscriptionEntityName);

            // Determine input is email address or contact; collect email list if input is contact
            EntityReference contactRef = null;
            List<Entity> emailList = null;

            if (contactOrAddressRef.LogicalName == "contact")
            {
                tracing.Trace($"Input is contact: {contactOrAddressRef.Id}. Retrieving active email addresses (boost_emailaddress) for this contact.");

                var qeEmail = new QueryExpression("boost_emailaddress")
                {
                    ColumnSet = new ColumnSet(true),
                    Criteria = new FilterExpression()
                };
                qeEmail.Criteria.AddCondition("boost_contactid", ConditionOperator.Equal, contactOrAddressRef.Id);
                // statecode 0 = Active
                qeEmail.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);

                var emailResults = orgService.RetrieveMultiple(qeEmail);
                emailList = emailResults?.Entities?.ToList() ?? new List<Entity>();

                tracing.Trace($"Retrieved {emailList.Count} active email addresses for contact {contactOrAddressRef.Name}.");
                contactRef = contactOrAddressRef; // use as customer/contact for new subs
            }
            else if (contactOrAddressRef.LogicalName == "boost_emailaddress")
            {
                tracing.Trace($"Input is boost_emailaddress: {contactOrAddressRef.Id}. Retrieving record to obtain boost_contactid.");
                // Retrieve the email address record to obtain its boost_contactid
                var emailEntity = orgService.Retrieve("boost_emailaddress", contactOrAddressRef.Id, new ColumnSet("boost_contactid"));
                if (emailEntity == null)
                {
                    tracing.Trace($"Could not retrieve boost_emailaddress {contactOrAddressRef.Name}. Aborting.");
                    return;
                }

                contactRef = emailEntity.GetAttributeValue<EntityReference>("boost_contactid");
                if (contactRef == null)
                {
                    tracing.Trace($"boost_emailaddress {contactOrAddressRef.Name} does not have a reference to contact (boost_contactid is null). Aborting.");
                    return;
                }

                tracing.Trace($"boost_emailaddress {contactOrAddressRef.Name} references contact {contactRef.Id}.");
                // emailList not used in this path; we will use contactOrAddressRef directly as the email lookup
            }
            else
            {
                throw new ArgumentException($"Unsupported entity type for contactOrAddressRef: {contactOrAddressRef.LogicalName}", nameof(contactOrAddressRef));
            }

            // Retrieve active subscriptions that belong to the organization (boost_customerid = orgRef) and are active
            var qeOrgSubs = new QueryExpression(SubscriptionEntityName)
            {
                ColumnSet = new ColumnSet(true),
                Criteria = new FilterExpression()
            };
            qeOrgSubs.Criteria.AddCondition(SubscriptionCustomerField, ConditionOperator.Equal, orgRef.Id);
            qeOrgSubs.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0); // active

            var orgSubs = orgService.RetrieveMultiple(qeOrgSubs).Entities;
            tracing.Trace($"Retrieved {orgSubs?.Count ?? 0} active subscriptions for organization {orgRef.Id}.");

            if (orgSubs == null || orgSubs.Count == 0)
            {
                tracing.Trace("No organization subscriptions found. Nothing to create.");
                return;
            }

            foreach (var orgSub in orgSubs)
            {
                // Extract product reference from the org subscription
                var productRef = orgSub.GetAttributeValue<EntityReference>(SubscriptionProductField);
                if (productRef == null)
                {
                    tracing.Trace($"Org subscription {orgSub.Id} missing {SubscriptionProductField}. Skipping.");
                    continue;
                }

                if (contactOrAddressRef.LogicalName == "contact")
                {
                    // Create one subscription per email address if available; otherwise create a contact-only subscription
                    if (emailList != null && emailList.Count > 0)
                    {
                        foreach (var email in emailList)
                        {
                            var newSub = new Entity(SubscriptionEntityName);
                            // set product
                            newSub[SubscriptionProductField] = productRef;
                            // set contact/customer
                            newSub[SubscriptionCustomerField] = contactRef;
                            newSub[SubscriptionContactField] = contactRef;
                            // set email address
                            newSub[SubscriptionAddressField] = email.ToEntityReference();
                            // optional start date
                            newSub[SubscriptionStartDateField] = DateTime.UtcNow;

                            var createdId = orgService.Create(newSub);
                            tracing.Trace($"Created subscription {createdId} for contact {contactRef.Id} and email {email.Id} based on product {productRef.Id}.");
                        }
                    }
                    else
                    {
                        // create a subscription with contact only
                        var newSub = new Entity(SubscriptionEntityName);
                        newSub[SubscriptionProductField] = productRef;
                        newSub[SubscriptionCustomerField] = contactRef;
                        newSub[SubscriptionContactField] = contactRef;
                        newSub[SubscriptionStartDateField] = DateTime.UtcNow;

                        var createdId = orgService.Create(newSub);
                        tracing.Trace($"Created subscription {createdId} for contact {contactRef.Id} (no email addresses) based on product {productRef.Id}.");
                    }
                }
                else // boost_emailaddress input
                {
                    // contactRef is set to the related contact
                    var newSub = new Entity(SubscriptionEntityName);
                    newSub[SubscriptionProductField] = productRef;
                    newSub[SubscriptionCustomerField] = contactRef;
                    newSub[SubscriptionContactField] = contactRef;
                    newSub[SubscriptionAddressField] = contactOrAddressRef;
                    newSub[SubscriptionStartDateField] = DateTime.UtcNow;

                    var createdId = orgService.Create(newSub);
                    tracing.Trace($"Created subscription {createdId} for email {contactOrAddressRef.Id} and contact {contactRef.Id} based on product {productRef.Id}.");
                }
            }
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

        //check if there is any active subscription for the given entity reference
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

        ///Deactivates the provided subscription entities.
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

        //Deactivates all active subscriptions related to the provided EntityReference.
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

        //check for status change and handle accordingly and deactivate related subscriptions if needed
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
                //IEnumerable<Entity> activeSubscriptions = SubscriptionMethods.GetActiveSubscriptions(new EntityReference(curEntity.LogicalName, curEntity.Id), service, tracing);
                //SubscriptionMethods.DisableSubscriptions(activeSubscriptions, service, tracing);

                SubscriptionMethods.DisableContactAddress(new EntityReference(curEntity.LogicalName, curEntity.Id), service, tracing);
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
