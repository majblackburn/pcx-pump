using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static DHS.BOOST.D365.Plugins.Subscription;

namespace DHS.BOOST.D365.Plugins
{        
    /// <summary>
    /// Provides subscription helper methods. All methods receive IOrganizationService via parameter injection.
    ///internal Adjust logical names and attribute names to match your CRM schema.
    /// </summary>
    public class SubscriptionMethods
    {
        // Adjust these constants to your solution
        private const string ProductEntityName = "boost_product";
        private const string ProductIdAttribute = "boost_productid";

        //private const string OrgProductLinkEntity = "new_organizationproduct";
        //private const string OrgProductOrgField = "new_organizationid";
        //private const string OrgProductProductField = "new_productid";

        private const string SubscriptionEntityName = SubscriptionMethodsAccessor.SubscriptionEntityLogicalName;
        private const string SubscriptionProductField = "boost_productid";
        private const string SubscriptionContactField = "boost_contactid";
        private const string SubscriptionAddressField = "boost_emailaddressid";
        private const string SubscriptionActualEndField = "boost_expectedenddate";
        private const string SubscriptionStartDateField = "boost_startdate";

        /// <summary>
        /// Bound to an organization (account) EntityReference. Returns product Entities that are default for that org.
        /// Caller must supply orgService.
        /// </summary>
        /// <summary>
        /// Returns product Entities that are default for the organization.
        /// Implementation now uses boost_is* attribute matching on organization and product entities
        /// (no intersect entity).
        /// Caller must supply orgService.
        /// </summary>
        public IEnumerable<Entity> GetOrgDefaultProducts(EntityReference organizationRef, IOrganizationService orgService)
        {
            if (organizationRef == null) throw new ArgumentNullException(nameof(organizationRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));

            // Retrieve the organization and get matched true products
            var orgEntity = orgService.Retrieve(organizationRef.LogicalName, organizationRef.Id, new ColumnSet(true));
            GetProductsByOrgBoostFlags(orgEntity, orgService, out var matchedTrue, out var _);
            return matchedTrue ?? Enumerable.Empty<Entity>();
        }
        /// <summary>
        /// Return two collections of products:
        /// - matchedTrue: products that match all organization boost flags that are true (product.<flag> == true for each org true flag)
        /// - matchedFalse: products that match all organization boost flags that are false (product.<flag> == false for each org false flag)
        ///
        /// A product may appear in both collections if it satisfies both sets of conditions.
        /// </summary>
        public void GetProductsByOrgBoostFlags(EntityReference organizationRef, IOrganizationService orgService, out IEnumerable<Entity> matchedTrue, out IEnumerable<Entity> matchedFalse)
        {
            if (organizationRef == null) throw new ArgumentNullException(nameof(organizationRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));

            var orgEntity = orgService.Retrieve(organizationRef.LogicalName, organizationRef.Id, new ColumnSet(true));
            GetProductsByOrgBoostFlags(orgEntity, orgService, out matchedTrue, out matchedFalse);
        }

        /// <summary>
        /// Overload that accepts a pre-retrieved organization entity to avoid an extra Retrieve call.
        /// </summary>
        public void GetProductsByOrgBoostFlags(Entity organizationEntity, IOrganizationService orgService, out IEnumerable<Entity> matchedTrue, out IEnumerable<Entity> matchedFalse)
        {
            if (organizationEntity == null) throw new ArgumentNullException(nameof(organizationEntity));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));

            // Find org attributes that follow the boost_is* pattern
            var boostAttributes = organizationEntity.Attributes
                .Where(kv => kv.Key.StartsWith("boost_is", StringComparison.OrdinalIgnoreCase))
                .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);

            var trueFlags = new List<string>();
            var falseFlags = new List<string>();

            foreach (var kv in boostAttributes)
            {
                var key = kv.Key;
                var value = kv.Value;

                // Treat boolean true/false and OptionSetValue (non-zero = true) as valid
                if (value is bool b)
                {
                    if (b) trueFlags.Add(key); else falseFlags.Add(key);
                }
                else if (value is OptionSetValue osv)
                {
                    if (osv.Value != 0) trueFlags.Add(key); else falseFlags.Add(key);
                }
                else if (value is int i)
                {
                    if (i != 0) trueFlags.Add(key); else falseFlags.Add(key);
                }
                // else ignore unsupported types
            }

            matchedTrue = Enumerable.Empty<Entity>();
            matchedFalse = Enumerable.Empty<Entity>();

            // Query products matching all true flags (AND)
            if (trueFlags.Any())
            {
                var trueQuery = new QueryExpression(ProductEntityName)
                {
                    ColumnSet = new ColumnSet(true),
                    Criteria = new FilterExpression(LogicalOperator.And)
                };

                foreach (var flag in trueFlags)
                {
                    trueQuery.Criteria.AddCondition(new ConditionExpression(flag, ConditionOperator.Equal, true));
                }

                matchedTrue = orgService.RetrieveMultiple(trueQuery).Entities;
            }

            // Query products matching all false flags (AND)
            if (falseFlags.Any())
            {
                var falseQuery = new QueryExpression(ProductEntityName)
                {
                    ColumnSet = new ColumnSet(true),
                    Criteria = new FilterExpression(LogicalOperator.And)
                };

                foreach (var flag in falseFlags)
                {
                    falseQuery.Criteria.AddCondition(new ConditionExpression(flag, ConditionOperator.Equal, false));
                }

                matchedFalse = orgService.RetrieveMultiple(falseQuery).Entities;
            }
        }


        /// <summary>
        /// Given a contact or address EntityReference and a collection of product Entities, creates a Subscription record for each product.
        /// </summary>
        public void CreateSubscriptions(EntityReference contactOrAddressRef, IEnumerable<Entity> products, IOrganizationService orgService)
        {
            if (contactOrAddressRef == null) throw new ArgumentNullException(nameof(contactOrAddressRef));
            if (products == null) throw new ArgumentNullException(nameof(products));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));

            foreach (var product in products)
            {
                var subscription = new Entity(SubscriptionEntityName);
                subscription[SubscriptionProductField] = product.ToEntityReference();

                if (contactOrAddressRef.LogicalName == "contact")
                {
                    subscription[SubscriptionContactField] = contactOrAddressRef;
                }
                else
                {
                    subscription[SubscriptionAddressField] = contactOrAddressRef;
                }

                // Optional: set start date
                subscription[SubscriptionStartDateField] = DateTime.UtcNow;

                orgService.Create(subscription);
            }
        }

        /// <summary>
        /// Given a Contact or Address EntityReference, finds all related subscriptions and deactivates them (calls DisableSubscription).
        /// </summary>
        public void DisableContactAddress(EntityReference contactOrAddressRef, IOrganizationService orgService)
        {
            if (contactOrAddressRef == null) throw new ArgumentNullException(nameof(contactOrAddressRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));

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
                DisableSubscription(sub.Id, orgService);
            }
        }

        /// <summary>
        /// Deactivates a subscription by setting actual end date and transitioning state/status to inactive.
        /// </summary>
        public void DisableSubscription(Guid subscriptionId, IOrganizationService orgService)
        {
            if (subscriptionId == Guid.Empty) throw new ArgumentNullException(nameof(subscriptionId));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));

            // Set actual end date
            var toUpdate = new Entity(SubscriptionEntityName) { Id = subscriptionId };
            toUpdate[SubscriptionActualEndField] = DateTime.UtcNow;
            orgService.Update(toUpdate);

            // Try to set state to Inactive (1) using SetStateRequest; fallback to direct update if needed
            try
            {
                var setState = new Microsoft.Crm.Sdk.Messages.SetStateRequest
                {
                    EntityMoniker = new EntityReference(SubscriptionEntityName, subscriptionId),
                    State = new OptionSetValue(1), // Inactive
                    Status = new OptionSetValue(2) // adjust status reason as appropriate in your system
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
    }
}
