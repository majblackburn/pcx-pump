using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.IdentityModel.Metadata;
using System.Runtime.Remoting.Services;
using System.ServiceModel;

namespace DHS.BOOST.D365.Plugins
{
    /// <summary>
    /// Register on Create and Update of Contact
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
                Entity curContact = (Entity)context.InputParameters["Target"];
                Entity preContact = null;

                // Support only for Create or Update message
                if (!(context.MessageName == "Create"
                    || context.MessageName == "Update"))
                    return;

                // Ensure the target entity is of type "contact"
                if (curContact.LogicalName != "contact")
                {
                    return;//ignore
                }

                try
                {
                    tracer.Trace($"Contact: Message={context.MessageName}, Stage={context.Stage}, Mode={context.Mode}");
                    if (context.MessageName == "Create")
                    {
                        OnCreation(curContact);
                    }
                    else if (context.MessageName == "Update")
                    {
                        //Only create new records if email or organization is changed
                        //Make sure Pre and Post Images are available
                        if (context.PreEntityImages.Contains("Image"))
                            preContact = context.PreEntityImages["Image"];
                        else
                            throw new InvalidPluginExecutionException("Update processing requires a Pre Image for Contact.");
                        if (context.PostEntityImages.Contains("Image"))
                            curContact = context.PostEntityImages["Image"];
                        else
                            throw new InvalidPluginExecutionException("Update processing requires a Post Image for Contact.");

                        OnOrgChange(preContact, curContact);
                        OnEmailChange(preContact, curContact);
                        SubscriptionMethods.OnStatusChange(curContact, preContact, service, tracer);
                    }
                }
                catch (FaultException<OrganizationServiceFault> ex)
                {
                    throw new InvalidPluginExecutionException("An error occurred in Contact.cs plugin.", ex);
                }

                catch (Exception ex)
                {
                    tracer.Trace("Contact.cs: {0}", ex.ToString());
                    throw;
                }
                return;
            }
        }
        // Given an EntityReference, retrieve the record and return the "name" field
        private String GetEntityReferenceName(EntityReference record)
        {
            //retrieve Name field value
            ColumnSet columnsToRetrieve = new ColumnSet("name");
            Entity orgRecord = service.Retrieve(record.LogicalName, record.Id, columnsToRetrieve);
            string name = null;

            if (orgRecord != null)
            {
                name = AttributeHelperClass.SafeGetAttribute<string>(orgRecord, "name");
            }
            tracer.Trace("Get record Name: " + name);
            return name;
        }

        
        private void OnCreation(Entity thisContact)
        {
            tracer.Trace("OnCreation()");
            string primaryEmail = AttributeHelperClass.SafeGetAttribute<string>(thisContact, "emailaddress1");
            string fullname = AttributeHelperClass.SafeGetAttribute<string>(thisContact, "fullname");
            EntityReference organizationid = AttributeHelperClass.SafeGetAttribute<EntityReference>(thisContact, "boost_organizationid");

            //create email address
            if (!string.IsNullOrEmpty(primaryEmail))
            {
                Entity newEmail = new Entity("boost_emailaddress");
                newEmail["boost_contactid"] = new EntityReference("contact", thisContact.Id);
                newEmail["boost_emailaddress"] = primaryEmail;
                Guid nemwEmailGuid = service.Create(newEmail);
                tracer.Trace($"Created contact {nemwEmailGuid} for: {fullname}");
            }

            //Question: still auto create Subscription for the new contact with org? how about the start date?
            //create contact affiliation
            //todo: handle start/end date nulls in SubscriptionMethods
            if (organizationid != null)
            {
                Entity newContactAffiliation = new Entity("boost_contactaffiliation");
                newContactAffiliation["boost_contactid"] = new EntityReference("contact", thisContact.Id);
                newContactAffiliation["boost_organizationid"] = new EntityReference(organizationid.LogicalName, organizationid.Id);
                string orgName = GetEntityReferenceName(organizationid);
                Guid newContactAffiliationGuid = service.Create(newContactAffiliation);
                tracer.Trace($"Created New Contact Affiliation {newContactAffiliationGuid} for Contact: {fullname}");
            }
        }

        //todo: split into 2 functions: 1. check if changed. 2. create record
        private void OnOrgChange(Entity preContact, Entity curContact) 
        {
            tracer.Trace("OnOrgChange()");
            EntityReference organizationid = AttributeHelperClass.SafeGetAttribute<EntityReference>(curContact, "boost_organizationid");
            EntityReference pre_organizationid = AttributeHelperClass.SafeGetAttribute<EntityReference>(preContact, "boost_organizationid");

            //create contact affiliation if organization is changed
            if (organizationid != null && !organizationid.Equals(pre_organizationid))
            {
                Entity newContactAffiliation = new Entity("boost_contactaffiliation");
                newContactAffiliation["boost_contactid"] = new EntityReference("contact", curContact.Id);
                newContactAffiliation["boost_organizationid"] = new EntityReference(organizationid.LogicalName, organizationid.Id);
                string orgName = GetEntityReferenceName(organizationid);
                string fullname = AttributeHelperClass.SafeGetAttribute<string>(curContact, "fullname");

                newContactAffiliation["boost_name"] = fullname + " - " + orgName;
                tracer.Trace("boost_name=" + fullname + " - " + orgName);

                Guid newContactAffiliationGuid = service.Create(newContactAffiliation);
                
                tracer.Trace($"Created New Contact Affiliation for Contact: " + fullname);
            }
            else
            {
                tracer.Trace("Organization is not changed or is blank");
            }
        }
        private void OnEmailChange(Entity preContact, Entity curContact) 
        {
            tracer.Trace("OnEmailChange()");
            string primaryEmail = AttributeHelperClass.SafeGetAttribute<string>(curContact, "emailaddress1");
            string pre_primaryEmail = AttributeHelperClass.SafeGetAttribute<string>(preContact, "emailaddress1");
         
            //create email address if email is changed
            if (!string.IsNullOrEmpty(primaryEmail) && (pre_primaryEmail != primaryEmail))
            {
                Entity newEmail = new Entity("boost_emailaddress");
                newEmail["boost_contactid"] = new EntityReference("contact", curContact.Id);
                newEmail["boost_emailaddress"] = primaryEmail;
                Guid nemwEmailGuid = service.Create(newEmail);
                string fullname = AttributeHelperClass.SafeGetAttribute<string>(curContact, "fullname");
                tracer.Trace($"Created new email address for Contact: {fullname}");
                //todo: question: if email is changed, need deActivate previous email address record?and its subscription?
                //create new Subscriptions for new email address??
            }
        }
    }
}
