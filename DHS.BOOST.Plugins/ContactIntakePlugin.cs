using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Text;
using System.Threading.Tasks;

namespace DHS.BOOST.Plugins
{
    /// <summary>
    /// This plugin is designed to run on the create of a work package and to run async
    /// It will query the assignment creation options entity to match category and process type
    /// assignment creation options with a null process type will be matched as well (they are used as a wildcard)
    /// if there are assignments to create the work package will be updated first to let the assignment permissoins plugin know to not update permissions
    /// create the assignemnts
    /// Update the work package to unset the flag to not run assignment permissions which will trigger the work package update and set all the permissions for the new assignments
    /// </summary>
    public class ContactIntakePlugin : IPlugin
    {
        private IPluginExecutionContext context;
        private IOrganizationService service;
        private ITracingService tracer;

        private const string contactEntityName = "contact";
        private const string contactForeignKeyField = "boost_";
        private const string orgEntityName = "account";
        private const string contactIntakeEntityName = "boost_contactintake";
        private const string procControlField = "boost_processintake";

        public void Execute(IServiceProvider serviceProvider)
        {
            tracer = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            //Logger.Trace("ClearanceNameConcatonationPlugin started");

            // Obtain the execution context from the service provider.
            context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            // Get a service instance
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            service = serviceFactory.CreateOrganizationService(context.UserId);

            // The InputParameters collection contains all the data passed in the message request.
            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity)
            {
                var intake = context.InputParameters["Target"] as Entity;
                if (intake.LogicalName != contactIntakeEntityName)
                    return;
                // only proceed if value present, boolean and true.
                if (!intake.Attributes.Contains(procControlField) 
                    || !intake.TryGetAttributeValue(procControlField, out bool procIntake)
                    || !procIntake)
                    return;

                if (context.MessageName == "Update")
                {
                    if (context.PostEntityImages.Contains("image"))
                        intake = context.PostEntityImages["image"];
                    else
                        throw new InvalidPluginExecutionException("Update processing requires a Post Image with all \"boost_\" attributes present");
                }
                Entity contact = ExtractContact(intake);
                if (contact != null)
                {
                    Guid contactId = service.Create(contact);
                    tracer.Trace($"Created contact {contactId}");
                }
            }
        }

        private Entity ExtractContact(Entity intake)
        {
            var contactFieldMapping = GetFieldMap(service, contactEntityName);
            return ExtractEntity(intake, contactEntityName, contactFieldMapping);
        }

        private Dictionary<string, string> GetFieldMap(IOrganizationService data, string contactEntityName)
        {
            Dictionary<string, string> derivedMap = null;
            if (data != null) {

                // implement a way to get field mapping from a config entity if needed.
                var maps = data.RetrieveMultiple(new QueryExpression()
                {
                    EntityName = "boost_intakemapping",
                    ColumnSet = new ColumnSet("boost_intakecolumn", "boost_targetcolumn"),
                    Criteria = new FilterExpression()
                    {
                        Conditions =
                        {
                            new ConditionExpression("boost_targetentity", ConditionOperator.Equal, contactEntityName)
                        }
                    }
                });
                if (maps?.Entities.Count > 0)
                {
                    derivedMap = new Dictionary<string, string>();
                    foreach (var map in maps.Entities)
                    {
                        if (map.Contains("boost_intakecolumn") && map.Contains("boost_targetcolumn"))
                        {
                            derivedMap[map.GetAttributeValue<string>("boost_intakecolumn")] = map.GetAttributeValue<string>("boost_targetcolumn");
                        }
                    }
                    return derivedMap;
                }
            }
            if (derivedMap == null)
            if (contactEntityName == "contact")
                derivedMap =  new Dictionary<string, string>()
                {
                    { "boost_namefirst", "firstname" },
                    { "boost_namelast", "lastname" } ,
                    { "boost_modifiedon", "boost_modifiedon" },
                    { "boost_createdby", "boost_createdby" } ,
                    { "boost_createdon", "boost_createdon" },
                    { "boost_title", "jobtitle" } ,
                    { "boost_legacydbkey", "boost_pdbcontactdbkey" },
                    { "boost_phonedesk", "telephone1" },
                    { "boost_phonemobile", "mobilephone" } ,
                    { "boost_phonemobile2", "telephone2" },
                    { "boost_phonesecure", "telephone3" } ,
                    { "boost_workstate", "address1_state" },
                    { "boost_workcity", "address1_city" } ,
                    { "boost_notes", "description" }
                };
            else derivedMap =  new Dictionary<string, string>();

            return derivedMap;
        }
        

        private Entity ExtractEntity(Entity intake, string entityName, Dictionary<string, string> fieldMapping)
        {
            Entity entity = new Entity(entityName);
            foreach (var map in fieldMapping)
            {
                if (intake.Attributes.Contains(map.Key) && intake.Attributes[map.Key] != null)
                {
                    entity[map.Value] = intake[map.Key];
                }
            }
            return entity;
        }
    }
}
