using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;

namespace DHS.BOOST.D365.Plugins
{
    /// <summary>
    /// This plugin is to create new Contact Email Address and Contact Affiliation records when a Contact is created or updated.
    /// </summary>
    public class Contact : IPlugin
    {
        private IPluginExecutionContext context;
        private IOrganizationService service;
        private ITracingService tracer;

        public void Execute(IServiceProvider serviceProvider)
        {
            tracer = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            service = serviceFactory.CreateOrganizationService(context.UserId);

            // The InputParameters collection contains all the data passed in the message request.
            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
            {
                Entity thisContact = (Entity)context.InputParameters["Target"];
                // Ensure the target entity is of type "contact"
                if (!(context.MessageName == "Create" || context.MessageName == "Update")
                || !context.InputParameters.Contains("Target") || !(context.InputParameters["Target"] is Entity))
                    return;

                if (context.MessageName == "Update")
                {
                    if (context.PostEntityImages.Contains("postimage"))
                        thisContact = context.PostEntityImages["postimage"];
                    else
                        throw new InvalidPluginExecutionException("Update processing requires a Post Image for Contact.");
                }

                string primaryEmail = thisContact.Contains("emailaddress1") ? thisContact.GetAttributeValue<string>("emailaddress1") : null;
                string fullname = thisContact.Contains("fullname") ? thisContact.GetAttributeValue<string>("fullname").ToString() : null;
                EntityReference organizationid = thisContact.Contains("boost_organizationid") ? thisContact.GetAttributeValue<EntityReference>("boost_organizationid") : null;

                if (fullname == null)
                {
                    //retrieve fullname for trace log
                    ColumnSet columnsToRetrieve = new ColumnSet("fullname");
                    Entity thisContactRecord = service.Retrieve("contact", thisContact.Id, columnsToRetrieve);

                    if (thisContactRecord != null)
                    {
                        fullname = thisContactRecord.GetAttributeValue<string>("fullname");
                    }
                }

                //create email address
                if (!string.IsNullOrEmpty(primaryEmail))//Create new Email Address
                {

                    Entity newEmail = new Entity("boost_emailaddress");
                    newEmail["boost_contactid"] = new EntityReference("contact", thisContact.Id);
                    newEmail["boost_emailaddress"] = primaryEmail;
                    newEmail["boost_name"] = primaryEmail;
                    Guid nemwEmailGuid = service.Create(newEmail);
                    tracer.Trace($"Created contact {nemwEmailGuid} for:" + fullname);
                }

                //create contact affliation
                if (organizationid!=null)//Create new Contact Affiliation
                {
                    Entity newContactAffiliation = new Entity("boost_contactaffiliation");
                    newContactAffiliation["boost_contactid"] = new EntityReference("contact", thisContact.Id);
                    newContactAffiliation["boost_organizationid"] = new EntityReference(organizationid.LogicalName, organizationid.Id);
                    Guid newContactAffiliationGuid = service.Create(newContactAffiliation);
                    tracer.Trace($"Created New Contact Affiliation {newContactAffiliationGuid} for Contact: " + fullname);
                }
                return;
            }
        }
    }
}
