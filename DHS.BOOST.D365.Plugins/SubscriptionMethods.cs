using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Client;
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
    /// Provides subscription creation/disable helper methods.
    /// </summary>
    /// 
    //Current support:
    //1. CreateSubscriptions - creates subscriptions for a contact or email address based on organization default products
    //2. DisableContactAddress - deactivates all subscriptions for that contact or email address
    //3. DisableSubscription - deactivates a single subscription by id
    //4. GetActiveSubscriptions - retrieves all active subscriptions for a contact, email address, or product
    //5. OnStatusChange - handles status changes for contact, email address,//todo: contact affiliation, product, subscription entities


    //Currently not supported:
    //1. OnStatusChange - product disabled, org is disabled -> deactivate related subscriptions
    public class SubscriptionMethods
    {
        // Entity and attribute names
        private const string ProductEntityName = "boost_product";
        private const string ProductIdAttribute = "boost_productid";

        private const string SubscriptionEntityName = "boost_subscription";
        private const string SubscriptionProductField = "boost_productid";
        private const string SubscriptionContactField = "boost_contactid";
        private const string SubscriptionAddressField = "boost_emailaddressid";
        private const string SubscriptionActualEndField = "boost_actualenddate";
        private const string SubscriptionExpectedEndField = "boost_expectedenddate";
        private const string SubscriptionStartDateField = "boost_startdate";
        private const string SubscriptionCustomerField = "boost_customerid";
        private const string EmailAddressEntityName = "boost_emailaddress";
        private const string EmailAddressField = "boost_emailaddress";

        /// Creates subscription records for all default products for the organization
        public static void CreateSubscriptions(string traceName, EntityReference contactOrAddressRef,
            EntityReference orgRef, DateTime startDate, DateTime endDate, IOrganizationService orgService, ITracingService tracing)
        {
            tracing.Trace("CreateSubscriptions()");

            //todo: handle start/end date nulls in SubscriptionMethods
            if (startDate == null || startDate == DateTime.MinValue)
            {
                startDate = DateTime.UtcNow;
                tracing.Trace($"CreateSubscription: start date not provided; defaulting to UtcNow: {startDate:o}");
            }
            if (endDate == null || endDate == DateTime.MinValue)
            {
                endDate = DateTime.UtcNow;
                tracing.Trace($"CreateSubscription: End date not provided; defaulting to UtcNow: {endDate:o}");
            }
            // Pseudocode:
            // 1. Validate inputs: contactOrAddressRef, orgRef, orgService not null.
            // 2. If contactOrAddressRef.LogicalName == "contact":
            //      - Query active boost_emailaddress records where boost_contactid == contact.Id
            //      - Save as emailList (could be empty)
            // 3. Else if contactOrAddressRef.LogicalName == "boost_emailaddress":
            //      - Retrieve this boost_emailaddress record to get its boost_contactid (contactRef)
            //      - If contactRef missing, trace and abort / return
            // 4. Query active subscriptions for orgRef.Id and statecode == 0
            //      - These are the organization's active default subscriptions from which to derive products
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

            tracing.Trace("Creating subscriptions:  " + SubscriptionEntityName);

            // Determine input is email address or contact; collect email list if input is contact
            EntityReference contactRef = null;
            List<Entity> emailList = null;

            if (contactOrAddressRef.LogicalName == "contact")
            {
                tracing.Trace($"Input is contact: {contactOrAddressRef.Id}. Retrieving active email addresses (boost_emailaddress) for this contact.");
                emailList = GetContactEmailAddressList(contactOrAddressRef, orgService, tracing);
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

            // Retrieve active subscriptions that belong to the organization orgRef and are active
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
                            if (startDate == null || startDate == DateTime.MinValue)
                            {
                                tracing.Trace("Start date is null, defaulting to UtcNow");
                            }
                            if (endDate == null || endDate == DateTime.MinValue)
                            {
                                tracing.Trace("End date is null, defaulting to UtcNow");
                            }

                            var newSub = new Entity(SubscriptionEntityName);
                            // set product
                            newSub[SubscriptionProductField] = productRef;
                            // set contact/customer
                            newSub[SubscriptionCustomerField] = contactRef;
                            // set email address
                            newSub[SubscriptionAddressField] = email.ToEntityReference();
                            // optional start date
                            newSub[SubscriptionStartDateField] = startDate;
                            newSub[SubscriptionExpectedEndField] = endDate;

                            var createdId = orgService.Create(newSub);
                            tracing.Trace($"Created subscription {createdId} for contact {contactRef.Id} and email {email.Id} based on product {productRef.Id}.");
                        }
                    }
                    else
                    {
                        tracing.Trace($"No email. Ignore creation");
                    }
                }
                else // boost_emailaddress input
                {
                    // contactRef is set to the related contact
                    var newSub = new Entity(SubscriptionEntityName);
                    newSub[SubscriptionProductField] = productRef;
                    newSub[SubscriptionCustomerField] = contactRef;
                    newSub[SubscriptionAddressField] = contactOrAddressRef;
                    newSub[SubscriptionStartDateField] = startDate;
                    newSub[SubscriptionExpectedEndField] = endDate;

                    var createdId = orgService.Create(newSub);
                    tracing.Trace($"Created subscription {createdId} for email {contactOrAddressRef.Id} and contact {contactRef.Id} based on product {productRef.Id}.");
                }
            }
        }

        public static List<Entity> GetContactEmailAddressList(EntityReference contactOrAddressRef, IOrganizationService orgService, ITracingService tracing)
        {
            List<Entity> emailList = null;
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
            return emailList;
        }
        /// Given a Contact or Address EntityReference, finds all related subscriptions and deactivate them.
        public static void DisableContactAddress(EntityReference contactOrAddressRef, IOrganizationService orgService, ITracingService tracing)
        {
            tracing.Trace("DisableContactAddress()");
            if (contactOrAddressRef == null) throw new ArgumentNullException(nameof(contactOrAddressRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));
            tracing.Trace("Disabling subscriptions for: " + contactOrAddressRef.LogicalName + " Name: " + contactOrAddressRef.Name);
            //todo: question: how about default products changing over time? should we handle that here?

            var qe = new QueryExpression(SubscriptionEntityName)
            {
                ColumnSet = new ColumnSet(true),
                Criteria = new FilterExpression()
            };

            if (contactOrAddressRef.LogicalName == "contact")
            {
                qe.Criteria.AddCondition(SubscriptionCustomerField, ConditionOperator.Equal, contactOrAddressRef.Id);
            }
            else if (contactOrAddressRef.LogicalName == "boost_emailaddress")
            {
                qe.Criteria.AddCondition(SubscriptionAddressField, ConditionOperator.Equal, contactOrAddressRef.Id);
            }
            else
            {
                throw new ArgumentException($"Unsupported entity type: {contactOrAddressRef.LogicalName}", nameof(contactOrAddressRef));
            }

            var subs = orgService.RetrieveMultiple(qe).Entities;
            foreach (var sub in subs)
            {
                DisableSubscriptionId(sub.Id, orgService, tracing);
            }
        }


        /// <summary>
        /// Deactivates a subscription by setting actual end date and transitioning state/status to inactive.
        /// </summary>
        public static void DisableSubscriptionId(Guid subscriptionId, IOrganizationService orgService, ITracingService tracing)
        {
            tracing.Trace("SubscriptionMethods::DisableSubscription()");
            if (subscriptionId == Guid.Empty) throw new ArgumentNullException(nameof(subscriptionId));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));

            var toUpdate = new Entity(SubscriptionEntityName) { Id = subscriptionId };
            try
            {
                EntityHelperClass.UpdateEntityAttributeValue(orgService, tracing, toUpdate, SubscriptionActualEndField, DateTime.UtcNow);
            }
            catch (Exception ex)
            {
                tracing.Trace($"Missing Data."); //for unit test code
            }

            tracing.Trace($"Updated {SubscriptionActualEndField}");

            //1:Inactive
            //2:status reason
            try
            {
                EntityHelperClass.DisableRecord(orgService, tracing, SubscriptionEntityName, subscriptionId, 1, 2);
            }
            catch (Exception ex)
            {
                tracing.Trace($"Missing Data."); //for unit test code
            }

            tracing.Trace("Disabled Subscription for {SubscriptionEntityName}");
        }


        /// <summary>
        /// Deactivates a subscription by setting actual end date and transitioning state/status to inactive.
        /// </summary>
        public static void ActiveSubscriptionId(Guid subscriptionId, IOrganizationService orgService, ITracingService tracing)
        {
            tracing.Trace("SubscriptionMethods::ActiveSubscriptionId()");
            if (subscriptionId == Guid.Empty) throw new ArgumentNullException(nameof(subscriptionId));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));

            var toUpdate = new Entity(SubscriptionEntityName) { Id = subscriptionId };
            try
            {
                EntityHelperClass.UpdateEntityAttributeValue(orgService, tracing, toUpdate, SubscriptionActualEndField, null);
            }
            catch (Exception ex)
            {
                tracing.Trace($"Missing Data."); //for unit test code
            }

            tracing.Trace($"Updated {SubscriptionActualEndField}");

            //1:Inactive
            //2:status reason
            try
            {
                EntityHelperClass.DisableRecord(orgService, tracing, SubscriptionEntityName, subscriptionId, 0, 1);
            }
            catch (Exception ex)
            {
                tracing.Trace($"Missing Data."); //for unit test code
            }

            tracing.Trace("Activated Subscription for {SubscriptionEntityName}");
        }

        /// <summary>
        /// Retrieves all active subscription records related to the provided EntityReference.
        /// Supported logical names: "contact", "boost_emailaddress", "boost_product".
        /// </summary>
        //BBTODO: have a generic design/config and method to get retrieve list of:
        //"what are all the address records for this contact?" 
        //"what are all the subscriptions for this account?"
        //"what are all the delivery attenpts for this subscription?"
        public static IEnumerable<Entity> GetActiveSubscriptions(EntityReference entityRef, IOrganizationService orgService, ITracingService tracing)
        {
            tracing.Trace("GetActiveSubscriptions()");
            if (entityRef == null) throw new ArgumentNullException(nameof(entityRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));
            if (tracing == null) tracing = new NullTracingService();

            tracing.Trace($"Retrieving active subscriptions for {entityRef.LogicalName} Id: {entityRef.Id}");

            string lookupField;
            switch (entityRef.LogicalName)
            {
                case "contact":
                    lookupField = SubscriptionCustomerField;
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


        //check for status changes and handle accordingly and deactivate related subscriptions if needed
        public static void OnStatusChange(Entity curEntity, Entity preEntity, IOrganizationService service, ITracingService tracing)
        {
            tracing.Trace("OnStatusChange()");
            // After loading Pre and Post images:
            OptionSetValue pre_state = AttributeHelperClass.SafeGetAttribute<OptionSetValue>(preEntity, "statecode");
            OptionSetValue post_state = AttributeHelperClass.SafeGetAttribute<OptionSetValue>(curEntity, "statecode");
            tracing.Trace($"{curEntity.LogicalName}: Pre statecode: {(pre_state != null ? pre_state.Value.ToString() : "null")}, Post statecode: {(post_state != null ? post_state.Value.ToString() : "null")}");

            //get record name for tracing
            string nameField;
            switch (curEntity.LogicalName)
            {
                case "contact":
                    nameField = AttributeHelperClass.SafeGetAttribute<string>(curEntity, "fullname");
                    break;
                case "boost_emailaddress":
                    nameField = AttributeHelperClass.SafeGetAttribute<string>(curEntity, "boost_name");
                    break;
                case "boost_contactaffiliation":
                    nameField = AttributeHelperClass.SafeGetAttribute<string>(curEntity, "boost_name");
                    break;
                case ProductEntityName: // "boost_product"
                    nameField = AttributeHelperClass.SafeGetAttribute<string>(curEntity, "boost_name");
                    //todo: Product got disabled
                    break;
                case SubscriptionEntityName: // todo: if org default product subscription got disabled
                    nameField = AttributeHelperClass.SafeGetAttribute<string>(curEntity, "boost_name");
                    break;
                default:
                    throw new ArgumentException($"Unsupported entity type: {curEntity.LogicalName}", nameof(curEntity));
            }

            // Status is changed to InActive
            bool becameInactive = post_state != null && post_state.Value == 1 && (pre_state == null || pre_state.Value != 1);
            if (becameInactive)
            {
                tracing.Trace($"{curEntity.LogicalName}: was deactivated (statecode changed to Inactive).");
                switch (curEntity.LogicalName)
                {
                    case "contact":
                        DisableContactAddress(new EntityReference(curEntity.LogicalName, curEntity.Id), service, tracing);
                        break;
                    case "boost_emailaddress":
                        DisableContactAddress(new EntityReference(curEntity.LogicalName, curEntity.Id), service, tracing);
                        break;
                    case "boost_contactaffiliation":
                        EntityReference contactRef = AttributeHelperClass.SafeGetAttribute<EntityReference>(curEntity, "boost_contactid");
                        EntityReference orgRef = AttributeHelperClass.SafeGetAttribute<EntityReference>(curEntity, "boost_organizationid");
                        SubscriptionMethods.DisableAffiliation(contactRef, orgRef, service, tracing);
                        break;
                    case ProductEntityName: // "boost_product"
                        //todo: Product got disabled
                        break;
                    case SubscriptionEntityName: //subscription got disabled;
                        break;
                    default:
                        throw new ArgumentException($"Unsupported entity type: {curEntity.LogicalName}", nameof(curEntity));
                }
            }

            //Status changed to Active
            bool becameActive = pre_state != null && pre_state.Value == 1 && (post_state == null || post_state.Value != 1);
            if (becameActive)
            {
                //todo: recreate?
                tracing.Trace($"{curEntity.LogicalName}: was activated (statecode changed to active).");
                //string fullname = SafeGetAttribute<string>(thisContact, "fullname");
                //tracer.Trace($"Contact {fullname} was activated (statecode changed to Active).");

                //// create new subscriptions for this Contact
                //EntityReference orgRef = SafeGetAttribute<EntityReference>(thisContact, "boost_orginazationid");
                //EntityReference emailRef = SafeGetAttribute<EntityReference>(thisContact, "boost_emailaddressid");
                //SubscriptionMethods.CreateSubscriptions(fullname, new EntityReference("contact", thisContact.Id), orgRef, emailRef, service, tracer);
            }

            if (!becameActive && !becameInactive)
            {
                tracing.Trace($"{curEntity.LogicalName}: status unchanged.");
            }
            else
            {
                tracing.Trace($"{curEntity.LogicalName}: was changed.");
            }
        }


        // Pseudocode :
        // 1. Validate input parameters: contactRef, orgRef, orgService. Use tracing fallback if tracing is null.
        // 2. Retrieve organization default subscriptions (entities of logical name boost_subscription) where
        //    boost_customerid == orgRef.Id and (optionally) statecode == 0 (active). Call this orgDefaultSubs.
        //    - Use ColumnSet to retrieve only the boost_productid field to reduce payload.
        // 3. From orgDefaultSubs build a distinct list of product ids:
        //    defaultProductIds = orgDefaultSubs.Select(s => s.GetAttributeValue<EntityReference>("boost_productid")?.Id)
        //                                      .Where(id != null).Distinct().ToList()
        // 4. If defaultProductIds is empty: trace and return (nothing to disable).
        // 5. Query for subscriptions belonging to the orgRef AND whose
        //    boost_productid is in defaultProductIds. Optionally filter for active subscriptions (statecode == 0).
        //    - This query can use ConditionOperator.In with the list of product guid values.
        // 6. Iterate over the matched subscriptions and call DisableSubscription(subscription.Id, orgService, tracing).
        // 7. Trace counts and any significant steps or early exits.
        // 8. Handle paging if many records (optional). This implementation will use a single RetrieveMultiple for simplicity,
        //    but will support retrieving up to 5000 by setting PageInfo similar to other helper methods if desired.

        public static void DisableAffiliation(EntityReference contactRef, EntityReference orgRef, IOrganizationService orgService, ITracingService tracing)
        {
            tracing = tracing ?? new NullTracingService();
            tracing.Trace("DisableAffiliation()");

            if (contactRef == null) throw new ArgumentNullException(nameof(contactRef));
            if (orgRef == null) throw new ArgumentNullException(nameof(orgRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));

            tracing.Trace($"Contact Id: {contactRef.Id}, Org Id: {orgRef.Id}");

            // 2. Retrieve org default subscriptions (only need product lookup)
            var qeOrgDefaults = new QueryExpression(SubscriptionEntityName)
            {
                ColumnSet = new ColumnSet(SubscriptionProductField),
                Criteria = new FilterExpression()
            };
            qeOrgDefaults.Criteria.AddCondition(SubscriptionCustomerField, ConditionOperator.Equal, orgRef.Id);
            // Consider only active organization default subscriptions
            qeOrgDefaults.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);

            var orgDefaultCollection = orgService.RetrieveMultiple(qeOrgDefaults);
            tracing.Trace($"Retrieved {orgDefaultCollection.Entities.Count} organization default subscriptions for org {orgRef.Id}.");

            // 3. Build distinct list of product ids
            var defaultProductIds = orgDefaultCollection.Entities
                .Select(e => e.GetAttributeValue<EntityReference>(SubscriptionProductField))
                .Where(er => er != null)
                .Select(er => er.Id)
                .Distinct()
                .ToList();

            if (defaultProductIds.Count == 0)
            {
                tracing.Trace("No default products found for organization. Nothing to disable.");
                return;
            }

            tracing.Trace($"Default product count: {defaultProductIds.Count}");

            //4. get list of email address for this ContactRef
            List<Entity> emailList = GetContactEmailAddressList(contactRef, orgService, tracing);


            // 5. Build distinct list of email ids
            var contactEmailIds = emailList
                .Select(e => e.GetAttributeValue<EntityReference>(EmailAddressField))
                .Where(er => er != null)
                .Select(er => er.Id)
                .Distinct()
                .ToList();

            if (contactEmailIds.Count == 0)
            {
                tracing.Trace("No email address found for this Contact. Nothing to disable. Todo??");
                return;
            }

            tracing.Trace($"This Contact all email address count: {contactEmailIds.Count}");


            // 6. Query contact subscriptions where product in defaultProductIds
            var qeContactSubs = new QueryExpression(SubscriptionEntityName)
            {
                ColumnSet = new ColumnSet(true),
                Criteria = new FilterExpression()
            };
            qeContactSubs.Criteria.AddCondition(SubscriptionCustomerField, ConditionOperator.Equal, contactRef.Id);

            // ConditionOperator.In requires object[] - convert GUIDs to object[]
            object[] productIdObjs = defaultProductIds.Cast<object>().ToArray();
            qeContactSubs.Criteria.AddCondition(SubscriptionProductField, ConditionOperator.In, productIdObjs);
            qeContactSubs.Criteria.AddCondition("boost_emailaddressid", ConditionOperator.In, contactEmailIds);

            // Only consider active subscriptions to disable (optional but generally desired)
            qeContactSubs.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);

            // Use paging in case there are many records
            qeContactSubs.PageInfo = new PagingInfo { PageNumber = 1, Count = 5000 };

            int totalFound = 0;
            EntityCollection page;
            do
            {
                page = orgService.RetrieveMultiple(qeContactSubs);
                if (page?.Entities != null && page.Entities.Count > 0)
                {
                    foreach (var sub in page.Entities)
                    {
                        try
                        {
                            DisableSubscriptionId(sub.Id, orgService, tracing);
                            totalFound++;
                        }
                        catch (Exception ex)
                        {
                            tracing.Trace($"Failed to disable subscription {sub.Id}: {ex.Message}");
                        }
                    }
                }

                if (page != null && page.MoreRecords)
                {
                    qeContactSubs.PageInfo.PageNumber++;
                    qeContactSubs.PageInfo.PagingCookie = page.PagingCookie;
                }
                else
                {
                    break;
                }
            } while (true);

            tracing.Trace($"Disabled {totalFound} subscriptions for contact {contactRef.Id} matching organization default products and matched emails.");
        }
    }
}
