using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IdentityModel.Metadata;
using System.Runtime.Remoting.Contexts;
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
        private const string LogicalNameToHandle = "contact";
        private const string PreImageName = "Image";
        private const string PostImageName = "Image";
        

        public void Execute(IServiceProvider serviceProvider)
        {
            if (serviceProvider == null) throw new ArgumentNullException(nameof(serviceProvider));

            var tracer = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            IPluginExecutionContext context = null;
            IOrganizationServiceFactory factory = null;
            IOrganizationService service = null;

            try
            {
                context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
                factory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
                service = factory.CreateOrganizationService(context.UserId);

                // Retrieve configured entity images if present
                Entity preImage = null;
                Entity postImage = null;

                if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
                {
                    Entity curContact = (Entity)context.InputParameters["Target"];
                    Entity preContact = null;

                    // Ensure the target entity is of type "contact"
                    if (curContact.LogicalName != "contact")
                    {
                        return; // ignore
                    }

                    tracer.Trace("Contact plugin started. Message: {0}, Stage: {1}, PrimaryEntityName: {2}", context.MessageName, context.Stage, context.PrimaryEntityName);

                    if (context.PreEntityImages != null && context.PreEntityImages.Contains(PreImageName) && context.PreEntityImages[PreImageName] is Entity pi)
                    {
                        preImage = pi;
                        tracer.Trace("PreImage '{0}' found.", PreImageName);
                    }
                    if (context.PostEntityImages != null && context.PostEntityImages.Contains(PostImageName) && context.PostEntityImages[PostImageName] is Entity po)
                    {
                        postImage = po;
                        tracer.Trace("PostImage '{0}' found.", PostImageName);
                    }

                    switch (context.MessageName)
                    {
                        case "Create":
                            tracer.Trace($"Created Contact.");
                            OnCreation(context, service, tracer, curContact);
                            break;
                        case "Update":
                            if (context.PreEntityImages.Contains("Image"))
                                preContact = context.PreEntityImages["Image"];
                            else
                            {
                                preContact = curContact;
                                tracer.Trace("PreImage not found, using Target entity for previous Contact.");
                            }
                            if (context.PostEntityImages.Contains("Image"))
                                curContact = context.PostEntityImages["Image"];
                            else
                            {
                                tracer.Trace("PostImage not found, using Target entity for current Contact.");
                            }

                            HandleUpdate(context, service, tracer, preContact, curContact);
                            break;
                        default:
                            tracer.Trace("Contact plugin: Message {0} not handled.", context.MessageName);
                            break;
                    }
                }
                else if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is EntityReference targetRef)
                {
                    switch (context.MessageName)
                    {
                        case "Delete":
                            if (context.PreEntityImages.Contains("Image"))
                                preImage = context.PreEntityImages["Image"];
                            else
                                throw new InvalidPluginExecutionException("Delete processing requires a Pre Image for Contact.");
                            HandleDelete(context, service, tracer, preImage);
                            break;
                        default:
                            tracer.Trace("Contact plugin: Message {0} not handled.", context.MessageName);
                            break;
                    }
                }
            }
            catch (InvalidPluginExecutionException)
            {
                throw;
            }
            catch (Exception ex)
            {
                tracer?.Trace("Contact plugin error: {0}", ex.ToString());
                throw new InvalidPluginExecutionException($"An error occurred in Contact plugin: {ex.Message}", ex);
            }
        }
        private void OnCreation(IPluginExecutionContext context, IOrganizationService service, ITracingService tracer, Entity thisContact)
        {
            tracer.Trace("OnCreation()");
            string primaryEmail = AttributeHelperClass.SafeGetAttribute<string>(thisContact, "emailaddress1");
            string fullname = AttributeHelperClass.SafeGetAttribute<string>(thisContact, "fullname");
            EntityReference organizationid = AttributeHelperClass.SafeGetAttribute<EntityReference>(thisContact, "boost_organizationid");
            EntityReference boost_stateid = AttributeHelperClass.SafeGetAttribute<EntityReference>(thisContact, "boost_stateid");

            if (context.Stage > 30 || context.Mode == 1)// postoperation or asynchronous
            {
                tracer.Trace("PostOperation logic");
                //create email address
                if (!string.IsNullOrEmpty(primaryEmail))
                {
                    tracer.Trace("Creating email address record for: " + fullname + ", email: " + primaryEmail);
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
                    tracer.Trace("Creating contact affiliation record for: " + fullname);
                    Entity newContactAffiliation = new Entity("boost_contactaffiliation");
                    newContactAffiliation["boost_contactid"] = new EntityReference("contact", thisContact.Id);
                    newContactAffiliation["boost_organizationid"] = new EntityReference(organizationid.LogicalName, organizationid.Id);
                    string orgName = AttributeHelperClass.GetEntityReferenceName(service, organizationid, tracer);
                    Guid newContactAffiliationGuid = service.Create(newContactAffiliation);
                    tracer.Trace($"Created New Contact Affiliation {newContactAffiliationGuid} for Contact: {fullname}, Org: {orgName}");
                }
            }
            if (context.Stage <=20 || context.Mode == 1)// PreOperation or PreValidation
            {
                tracer.Trace("PreOperation logic");
                //populate address1_stateorprovince from boost_stateid if boost_stateid is not empty
                if (boost_stateid != null)
                {
                    tracer.Trace("Setting address1_stateorprovince from boost_stateid for: " + fullname);
                    string stateName = AttributeHelperClass.GetEntityReferenceName(service, boost_stateid, tracer);
                    thisContact["address1_stateorprovince"] = stateName;
                    tracer.Trace("Updating address1_stateorprovince to: " + stateName);
                }
            }
        }
        private void HandleUpdate(IPluginExecutionContext context, IOrganizationService service, ITracingService tracer, Entity preContact, Entity curContact)
        {
            tracer.Trace("HandleUpdate()");

            OnOrgChange(context, service, tracer, preContact, curContact);
            OnEmailChange(context, service, tracer, preContact, curContact);
            OnStateChange(context, service, tracer, preContact, curContact);
            SubscriptionMethods.OnStatusChange(curContact, preContact, service, tracer);
        }

        private void HandleDelete(IPluginExecutionContext context, IOrganizationService service, ITracingService tracing, Entity preImage)
        {
            tracing.Trace("HandleDelete(): Email Deletion is currently not supported!");
            /*
            //todo: disable or delete all related subscriptions??
            */
        }
        //todo: split into 2 functions: 1. check if changed. 2. create record
        private void OnOrgChange(IPluginExecutionContext context, IOrganizationService service, ITracingService tracer, Entity preContact, Entity curContact) 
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
                string orgName = AttributeHelperClass.GetEntityReferenceName(service, organizationid, tracer); 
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
        private void OnEmailChange(IPluginExecutionContext context, IOrganizationService service, ITracingService tracer, Entity preContact, Entity curContact) 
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
            else
            {
                tracer.Trace("primaryEmail is not changed or is blank");
            }
        }

        private void OnStateChange(IPluginExecutionContext context, IOrganizationService service, ITracingService tracer, Entity preContact, Entity curContact)
        {
            tracer.Trace("OnStateChange()");
            EntityReference boost_stateid = AttributeHelperClass.SafeGetAttribute<EntityReference>(curContact, "boost_stateid");
            EntityReference pre_boost_stateid = AttributeHelperClass.SafeGetAttribute<EntityReference>(preContact, "boost_stateid");

            //update address1_stateorprovince if boost_stateid is changed
            if (boost_stateid != null && !boost_stateid.Equals(pre_boost_stateid))
            {
                curContact["address1_stateorprovince"] = AttributeHelperClass.GetEntityReferenceName(service, boost_stateid, tracer);
                tracer.Trace("Updated address1_stateorprovince to: " + curContact["address1_stateorprovince"]);
            }
            else
            {
                tracer.Trace("stateid is not changed or is blank");
            }
        }
    }
}
