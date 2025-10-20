using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static DHS.BOOST.D365.Plugins.ContactAffiliation;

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
        /// Return a static list for now; TODO: in future this may be driven by organization attributes.
        /// </summary>
        public IEnumerable<Entity> GetOrgDefaultProducts(EntityReference organizationRef, IOrganizationService orgService)
        {
            if (organizationRef == null) throw new ArgumentNullException(nameof(organizationRef));
            if (orgService == null) throw new ArgumentNullException(nameof(orgService));

            //set up a static list of default products for now
            var defaultProductIds = new List<Guid>
            {
                new Guid("e62f54d1-22a9-f011-bbd3-001dd8096189"), // TODO with linked attributes
                new Guid("e731bc84-20a9-f011-bbd3-001dd8069576"),
                new Guid("33333333-3333-3333-3333-333333333333")
            };

            // Convert GUIDs to lightweight Entity instances representing the products.
            // We set the Id and also the product id attribute to keep the entity consistent if callers inspect attributes.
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
                else //todo: support email address later
                {
                    // Assume it's an address and get the corresponding ContactId
                }

                // Optional: set start date
                subscription[SubscriptionStartDateField] = DateTime.UtcNow;//todo:How to setup start date? and End date?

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
