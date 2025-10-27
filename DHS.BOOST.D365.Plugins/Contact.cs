using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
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
                Entity thisContact = (Entity)context.InputParameters["Target"];
                Entity thisPreContact = null;

                // Support only for Create or Update message
                if (!(context.MessageName == "Create"
                    || context.MessageName == "Update"))
                    return;

                // Ensure the target entity is of type "contact"
                if (thisContact.LogicalName != "contact")
                    throw new InvalidPluginExecutionException("This plugin must only be registered on Contact");

                try
                {
                    string primaryEmail = SafeGetAttribute<string>(thisContact, "emailaddress1");
                    string fullname = SafeGetAttribute<string>(thisContact, "fullname");
                    EntityReference organizationid = SafeGetAttribute<EntityReference>(thisContact, "boost_organizationid");

                    if (context.MessageName == "Create")
                    {
                        //create email address
                        if (!string.IsNullOrEmpty(primaryEmail))
                        {
                            Entity newEmail = new Entity("boost_emailaddress");
                            newEmail["boost_contactid"] = new EntityReference("contact", thisContact.Id);
                            newEmail["boost_emailaddress"] = primaryEmail;
                            newEmail["boost_name"] = primaryEmail;
                            Guid nemwEmailGuid = service.Create(newEmail);
                            tracer.Trace($"Created contact {nemwEmailGuid} for: {fullname}");
                        }

                        //create contact affiliation
                        if (organizationid != null)
                        {
                            Entity newContactAffiliation = new Entity("boost_contactaffiliation");
                            newContactAffiliation["boost_contactid"] = new EntityReference("contact", thisContact.Id);
                            newContactAffiliation["boost_organizationid"] = new EntityReference(organizationid.LogicalName, organizationid.Id);
                            string orgName = GetEntityReferenceName(organizationid);
                            newContactAffiliation["boost_name"] = fullname + " - " + orgName;
                            Guid newContactAffiliationGuid = service.Create(newContactAffiliation);
                            tracer.Trace($"Created New Contact Affiliation {newContactAffiliationGuid} for Contact: {fullname}");
                        }
                    }
                    else if (context.MessageName == "Update")
                    {
                        //Only create new records if email or organization is changed
                        //Make sure Pre and Post Images are available
                        if (context.PreEntityImages.Contains("image"))
                            thisPreContact = context.PreEntityImages["image"];
                        else
                            throw new InvalidPluginExecutionException("Update processing requires a Pre Image for Contact.");
                        if (context.PostEntityImages.Contains("image"))
                            thisContact = context.PostEntityImages["image"];
                        else
                            throw new InvalidPluginExecutionException("Update processing requires a Post Image for Contact.");

                        string pre_primaryEmail = SafeGetAttribute<string>(thisPreContact, "emailaddress1");
                        EntityReference pre_organizationid = SafeGetAttribute<EntityReference>(thisPreContact, "boost_organizationid");

                        //create email address if email is changed
                        if (!string.IsNullOrEmpty(primaryEmail) && (pre_primaryEmail != primaryEmail))
                        {
                            Entity newEmail = new Entity("boost_emailaddress");
                            newEmail["boost_contactid"] = new EntityReference("contact", thisContact.Id);
                            newEmail["boost_emailaddress"] = primaryEmail;
                            newEmail["boost_name"] = primaryEmail;
                            Guid nemwEmailGuid = service.Create(newEmail);
                            tracer.Trace($"Created contact {nemwEmailGuid} for: {fullname}");
                        }
                        else
                        {
                            tracer.Trace("Email is not changed or is blank");
                        }

                        //create contact affiliation if organization is changed
                        //todo: split into 2 mothods: 1. check if is changed 2. creation function
                        if (organizationid != null && !organizationid.Equals(pre_organizationid))
                        {
                            Entity newContactAffiliation = new Entity("boost_contactaffiliation");
                            newContactAffiliation["boost_contactid"] = new EntityReference("contact", thisContact.Id);
                            newContactAffiliation["boost_organizationid"] = new EntityReference(organizationid.LogicalName, organizationid.Id);
                            string orgName = GetEntityReferenceName(organizationid);
                            newContactAffiliation["boost_name"] = fullname + " - " + orgName;
                            tracer.Trace("boost_name=" + fullname + " - " + orgName);
                            Guid newContactAffiliationGuid = service.Create(newContactAffiliation);
                            tracer.Trace($"Created New Contact Affiliation {newContactAffiliationGuid} for Contact: " + fullname);
                        }
                        else
                        {
                            tracer.Trace("Organization is not changed or is blank");
                        }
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
                name = SafeGetAttribute<string>(orgRecord, "name");
            }
            tracer.Trace("Get record Name: " + name);
            return name;
        }

        // Given attribute value for an entity record
        private T SafeGetAttribute<T>(Entity e, string field)
        {
            return e.Contains(field) ? e.GetAttributeValue<T>(field) : default(T);
        }
    }
}
