using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Dhs.BOOST.Shared
{
    public class EntityQueryHelper
    {
        private IOrganizationService service;
        private const string IntakeLookups = "boost_intakelookups";
        public EntityQueryHelper(IOrganizationService orgService)
        {
            service = orgService;
        }

        internal Dictionary<string,Dictionary<string,string>> EntityReferenceFields
        {
            get { return entityReferenceFields == null ? Populate() : entityReferenceFields; }
        }

        private Dictionary<string, Dictionary<string,string>> Populate()
        {
            if (service == null)
                return null;
            var values = service.RetrieveMultiple(new QueryExpression()
            {
                EntityName = IntakeLookups,
                ColumnSet = new ColumnSet("boost_targetentity", "boost_intakecolumn", "boost_targetcolumn"),
                Criteria = new FilterExpression()
                {
                    Conditions =
                    {
                        new ConditionExpression("boost_islookupmapping", ConditionOperator.Equal, 1),
                        new ConditionExpression("boost_targetentity", ConditionOperator.NotNull),
                        new ConditionExpression("boost_intakecolumn", ConditionOperator.NotNull),
                        new ConditionExpression("boost_targetcolumn", ConditionOperator.NotNull)
                    }
                }
            });
            if (values?.Entities.Count == 0)
                return entityReferenceFields;

            foreach (var val in values.Entities)
            {
                var entityName = val.GetAttributeValue<string>("boost_targetentity");
                if (!entityReferenceFields.ContainsKey(entityName))
                    entityReferenceFields[entityName] = new Dictionary<string, string>();

                target = entityReferenceFields[entityName];
                var intakeColumn = val.GetAttributeValue<string>("boost_intakecolumn");
                var targetColumn = val.GetAttributeValue<string>("boost_targetcolumn");
                target[intakeColumn] = targetColumn;
            }
            return entityReferenceFields;
        }

        private Dictionary<string, Dictionary<string, string>> entityReferenceFields = null;

        public QueryExpression QueryEntitiesWithReference(string entityToQuery, EntityReference reference, string[] colset = null)
        {
            var entityRefs = EntityReferenceFields[entityToQuery];
            if (entityRefs == null || !entityRefs.Any() || !entityRefs.ContainsKey(reference.LogicalName))
                return null;

            var targetType = entityRefs[reference.LogicalName];
            var query = new QueryExpression(entityToQuery)
            {
                ColumnSet = colset == null ?  new ColumnSet(true): new ColumnSet(colset),
                Criteria = new FilterExpression(LogicalOperator.Or)
            };

            foreach (var field in targetType.Split(',')) 
            {
                query.Criteria.AddCondition(new ConditionExpression(field, ConditionOperator.Equal, reference.Id));
            }
            
            return query;
        }

        //private Dictionary<string, string> GetFieldMap(IOrganizationService data, string contactEntityName)
        //{
        //    Dictionary<string, string> derivedMap = null;
        //    if (data != null)
        //    {

        //        // implement a way to get field mapping from a config entity if needed.
        //        var maps = data.RetrieveMultiple(new QueryExpression()
        //        {
        //            EntityName = "boost_intakemapping",
        //            ColumnSet = new ColumnSet("boost_intakecolumn", "boost_targetcolumn"),
        //            Criteria = new FilterExpression()
        //            {
        //                Conditions =
        //                {
        //                    new ConditionExpression("boost_targetentity", ConditionOperator.Equal, contactEntityName)
        //                }
        //            }
        //        });
        //        if (maps?.Entities.Count > 0)
        //        {
        //            derivedMap = new Dictionary<string, string>();
        //            foreach (var map in maps.Entities)
        //            {
        //                if (map.Contains("boost_intakecolumn") && map.Contains("boost_targetcolumn"))
        //                {
        //                    derivedMap[map.GetAttributeValue<string>("boost_intakecolumn")] = map.GetAttributeValue<string>("boost_targetcolumn");
        //                }
        //            }
        //            return derivedMap;
        //        }
        //    }
        //    if (derivedMap == null)
        //        if (contactEntityName == "contact")
        //            derivedMap = new Dictionary<string, string>()
        //        {
        //            { "boost_namefirst", "firstname" },
        //            { "boost_namelast", "lastname" } ,
        //            { "boost_modifiedon", "boost_modifiedon" },
        //            { "boost_createdby", "boost_createdby" } ,
        //            { "boost_createdon", "boost_createdon" },
        //            { "boost_title", "jobtitle" } ,
        //            { "boost_legacydbkey", "boost_pdbcontactdbkey" },
        //            { "boost_phonedesk", "telephone1" },
        //            { "boost_phonemobile", "mobilephone" } ,
        //            { "boost_phonemobile2", "telephone2" },
        //            { "boost_phonesecure", "telephone3" } ,
        //            { "boost_workstate", "address1_state" },
        //            { "boost_workcity", "address1_city" } ,
        //            { "boost_notes", "description" }
        //        };
        //        else derivedMap = new Dictionary<string, string>();

        //    return derivedMap;
        //}
    }
}
