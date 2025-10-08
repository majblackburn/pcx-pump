using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace PCX.ProAlert.Common
{
    public class FetchHelperClass
    {
        public static EntityCollection ConvertFechtoQueryExpression(IOrganizationService service, string fetchQry)
        {
            EntityCollection response = null;
            FetchXmlToQueryExpressionRequest conversionRequest = new FetchXmlToQueryExpressionRequest
            {
                FetchXml = fetchQry

            };

            FetchXmlToQueryExpressionResponse conversionResponse = (FetchXmlToQueryExpressionResponse)service.Execute(conversionRequest);
            QueryExpression queryExpression = conversionResponse.Query;
            EntityCollection entityCollection = service.RetrieveMultiple(queryExpression);
            if (entityCollection != null)
            {
                response = entityCollection;
            }

            return response;
        }

    }

    public class EmailHelperClass
    {
        public static EntityReference GetRegardingObjectRef(IOrganizationService service, ITracingService logger, Entity entMessageInfo, string entGuid, string entName)
        {
            EntityReference regObjId = null;

            List<string> strCollist = new List<string>();
            EntityMetadata entityMetadata = MetaDataHelperClass.GetMetaData(service, entName);
            bool exist = MetaDataHelperClass.CheckMetaDataAttrbExist(logger, entityMetadata, "regardingobjectid");
            if (exist)
            {
                strCollist.Add("regardingobjectid");
            }
            else
            {
                exist = MetaDataHelperClass.CheckMetaDataAttrbExist(logger, entityMetadata, "objectid");
                if (exist)
                {
                    strCollist.Add("objectid");
                }
            }

            string keyColumnName = MetaDataHelperClass.GetEntityKeyColumnName(service, entName);
            Entity entInfo = TriggerDefinitionHelperClass.GetPluginTriggeredEntityInfo(service, logger, strCollist, new Guid(entGuid), entName, keyColumnName);
            if (entInfo != null)
            {
                if (entInfo.Contains("regardingobjectid"))
                {
                    regObjId = AttributeHelperClass.GetEntityReference("regardingobjectid", entInfo);
                    if (regObjId != null)
                    {
                        return regObjId;
                    }
                }
                else if (entInfo.Contains("objectid"))
                {
                    regObjId = AttributeHelperClass.GetEntityReference("objectid", entInfo);
                    if (regObjId != null)
                    {
                        return regObjId;
                    }
                }
            }

            Guid mappingGuid = AttributeHelperClass.GetEntityReferenceId("pcx_activityassociationmappingid", entMessageInfo);

            if (mappingGuid != Guid.Empty)
            {
                logger.Trace("mappingGuid : " + mappingGuid.ToString());
                Entity entAssociationMapping = ActivityAssociationHelperClass.GetActivityAssociationInfo(service, mappingGuid);
                if (entAssociationMapping != null)
                {
                    logger.Trace("entAssociationMapping NOT null");
                    string parentEntityName = AttributeHelperClass.GetStringFieldValue("pcx_associateactivitytoparententity", entAssociationMapping);
                    logger.Trace($"parentEntityName : {parentEntityName}");
                    string parentEntityLookUpColName = AttributeHelperClass.GetStringFieldValue("pcx_parententitylookupcolumnname", entAssociationMapping);
                    logger.Trace($"parentEntityLookUpColName : {parentEntityLookUpColName}");

                    if ((!string.IsNullOrEmpty(parentEntityName)) && (!string.IsNullOrEmpty(parentEntityLookUpColName)))
                    {
                        logger.Trace("parent entity name and lookup column name not null");

                        strCollist.Add(parentEntityLookUpColName);

                        Entity entityInfo = TriggerDefinitionHelperClass.GetPluginTriggeredEntityInfo(service, logger, strCollist, new Guid(entGuid), entName, keyColumnName);
                        if (entityInfo != null)
                        {
                            logger.Trace("entityinfo not null");
                            logger.Trace($"parentEntityLookUpColName : {parentEntityLookUpColName}");
                            //TODO remove code to get ent ref id , then create entity reference
                            // Guid wkpId = AttributeHelperClass.GetEntityReferenceId(parentEntityLookUpColName, entityInfo);
                            regObjId = AttributeHelperClass.GetEntityReference(parentEntityLookUpColName, entityInfo);
                            if (regObjId != null) //wkpId != Guid.Empty)
                            {
                                logger.Trace($"work package id : {regObjId.Id}");
                                //regObjId = new EntityReference(parentEntityName, wkpId);
                            }
                            else
                            {
                                logger.Trace($"{parentEntityLookUpColName} doesn't exist in entity {entName}");
                            }
                        }
                    }
                    else
                    {
                        regObjId = new EntityReference(entName, new Guid(entGuid.ToString()));

                    }
                }

                else
                {
                    regObjId = new EntityReference(entName, new Guid(entGuid.ToString()));

                }

            }
            else
            {
                regObjId = new EntityReference(entName, new Guid(entGuid.ToString()));
            }
            return regObjId;
        }

    }

    public class LogHelperClass
    {
        public static void LogEntityRefNotFoundMessage(ITracingService logger, Guid enityRefId, string entityRefName)
        {
            if (enityRefId.Equals(Guid.Empty))
            {
                logger.Trace($"{entityRefName} - entity not found!");
            }
        }
    }

    public class RelatedEntityHelperClass
    {
        public static List<Entity> GetEntityOrRelatedEntities(IOrganizationService service, ITracingService logger, string fetchQry)
        {
            logger.Trace($"FETCH : {fetchQry}");
            //FetchXmlToQueryExpressionRequest conversionRequest = new FetchXmlToQueryExpressionRequest
            //{
            //    FetchXml = fetchQry
            //};

            //      FetchXmlToQueryExpressionResponse conversionResponse = (FetchXmlToQueryExpressionResponse)service.Execute(conversionRequest);
            //    QueryExpression queryExpression = conversionResponse.Query;
            DataCollection<Entity> entities = service.RetrieveMultiple(new FetchExpression(fetchQry)).Entities;
            return entities.ToList();
        }
    }

    public class TeamHelperClass
    {
        public static Entity GetTeamProAlertNotificationSettings(IOrganizationService serviceSystemAccount, Guid TeamID)
        {
            QueryExpression query = new QueryExpression("team")
            {
                ColumnSet = new ColumnSet("pcx_proalertsendnotificationtomailbox", "pcx_sendproalertnotificationstoteammembers")
            };
            query.Criteria.AddCondition(new ConditionExpression("teamid", ConditionOperator.Equal, TeamID));
            EntityCollection entColl = serviceSystemAccount.RetrieveMultiple(query);
            if (entColl != null)
            {
                if (entColl.Entities.Count > 0)
                {
                    return entColl.Entities[0];
                }
            }
            return null;
        }
        public static EntityCollection UsersOnTeam(IOrganizationService service, Guid TeamID)
        {
            QueryExpression query = new QueryExpression("systemuser")
            {
                ColumnSet = new ColumnSet(true)
            };
            LinkEntity link = query.AddLink("teammembership", "systemuserid", "systemuserid");
            link.LinkCriteria.AddCondition(new ConditionExpression("teamid", ConditionOperator.Equal, TeamID));

            return service.RetrieveMultiple(query);

        }

        public static Guid GetTeamDefaultQueueId(IOrganizationService serviceSystemAccount, ITracingService logger, Guid TeamID)
        {
            logger.Trace($"GetTeamDefaultQueueId");
            string fetchQry = $@"
                                 <fetch top='1'>
                                  <entity name='team'>
                                    <attribute name='name' />
                                    <attribute name='queueid' />
                                    <attribute name='teamid' />
                                    <attribute name='pcx_proalertsendnotificationtomailbox'/>
                                    <attribute name='pcx_sendproalertnotificationstoteammembers'/>
                                    <filter>
                                      <condition attribute='teamid' operator='eq' value='{TeamID}'/>
                                    </filter>
                                   </entity>
                                </fetch>
                                ";
            FetchXmlToQueryExpressionRequest conversionRequest = new FetchXmlToQueryExpressionRequest
            {
                FetchXml = fetchQry
            };

            FetchXmlToQueryExpressionResponse conversionResponse = (FetchXmlToQueryExpressionResponse)serviceSystemAccount.Execute(conversionRequest);
            QueryExpression queryExpression = conversionResponse.Query;
            EntityCollection entColl = serviceSystemAccount.RetrieveMultiple(queryExpression);
            if (entColl != null)
            {
                logger.Trace($"GetTeamDefaultQueueId entcoll not null");
                if (entColl.Entities.Count > 0)
                {
                    Entity entQue = entColl.Entities[0];
                    if (entQue != null && entQue.Attributes.Contains("queueid"))
                    {
                        logger.Trace($"GetTeamDefaultQueueId entcoll not null and contains queueid");

                        EntityReference entRef = AttributeHelperClass.GetEntityReference("queueid", entQue);
                        logger.Trace($"Aliased Value {entRef.Id} {entRef.Name}");
                        return new Guid(entRef.Id.ToString());
                    }
                }
            }
            return Guid.Empty;
        }


        public static List<string> GetTeamMembersEmailAddresses(IOrganizationService serviceSystemAccount, ITracingService logger, Guid TeamID)
        {
            List<string> emailAddresses = new List<string>();
            EntityCollection entColUsersOnTeam = UsersOnTeam(serviceSystemAccount, TeamID);

            if (entColUsersOnTeam != null)
            {
                if (entColUsersOnTeam.Entities.Count > 0)
                {
                    logger.Trace($"users in team : {entColUsersOnTeam.Entities.Count}");
                    foreach (Entity entity in entColUsersOnTeam.Entities)
                    {
                        Guid userId = AttributeHelperClass.GetGuidValue(logger, entity, "systemuserid");
                        if (userId != Guid.Empty)
                        {
                            string strEmail = UserHelperClass.GetUserEmailAddress(serviceSystemAccount, userId);
                            if (!string.IsNullOrEmpty(strEmail))
                            {
                                emailAddresses.Add(strEmail);
                            }
                        }
                    }
                }
            }
            return emailAddresses;
        }

        public static List<EntityReference> GetTeamReferences(IOrganizationService serviceSystemAccount, List<string> teamNames)
        {
            // Create a list to store the EntityReferences of the teams
            List<EntityReference> teamReferences = new List<EntityReference>();

            // Retrieve EntityReferences for each team based on their names
            foreach (string teamName in teamNames)
            {
                QueryExpression query = new QueryExpression("team")
                {
                    ColumnSet = new ColumnSet("teamid")
                };
                query.Criteria.AddCondition("name", ConditionOperator.Equal, teamName.Trim()); // Trim to remove leading/trailing spaces

                EntityCollection teamEntities = serviceSystemAccount.RetrieveMultiple(query);

                if (teamEntities.Entities.Count == 1)
                {
                    Entity teamEntity = teamEntities.Entities[0];
                    EntityReference teamReference = teamEntity.ToEntityReference();
                    teamReferences.Add(teamReference);
                }
            }
            //TODO check if passing string is team ids
            if (teamReferences == null || teamReferences.Count <= 0)
            {
                //Retrieve EntityReferences for each team based on their id
                foreach (string teamName in teamNames)
                {
                    QueryExpression query = new QueryExpression("team")
                    {
                        ColumnSet = new ColumnSet("teamid")
                    };
                    query.Criteria.AddCondition("teamid", ConditionOperator.Equal, new Guid(teamName.Trim())); // Trim to remove leading/trailing spaces

                    EntityCollection teamEntities = serviceSystemAccount.RetrieveMultiple(query);

                    if (teamEntities.Entities.Count == 1)
                    {
                        Entity teamEntity = teamEntities.Entities[0];
                        EntityReference teamReference = teamEntity.ToEntityReference();
                        teamReferences.Add(teamReference);
                    }
                }
            }
            return teamReferences;
        }
    }

    public class UserHelperClass
    {
        public static string GetUserEmailAddress(IOrganizationService service, Guid userId)
        {
            string strEmail = string.Empty;
            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "systemuser",
                ColumnSet = new ColumnSet("internalemailaddress"),

                Criteria =
                {

                                Conditions =
                                {
                                    new ConditionExpression("systemuserid",ConditionOperator.Equal,userId)
                                },

                }
            };

            EntityCollection entUserColl = service.RetrieveMultiple(queryExpression);
            if (entUserColl != null)
            {
                Entity entUser = entUserColl.Entities.FirstOrDefault();
                if (entUser != null && entUser.Contains("internalemailaddress"))
                {
                    strEmail = entUser.GetAttributeValue<string>("internalemailaddress");
                }
            }
            return strEmail;
        }

        public static List<EntityReference> GetUserReferences(IOrganizationService serviceSystemAccount, List<string> userIds)
        {
            // Create a list to store the EntityReferences of the teams
            List<EntityReference> userReferences = new List<EntityReference>();

            // Retrieve EntityReferences for each team based on their names
            foreach (string userId in userIds)
            {
                QueryExpression query = new QueryExpression("systemuser")
                {
                    ColumnSet = new ColumnSet("systemuserid")
                };
                query.Criteria.AddCondition("systemuserid", ConditionOperator.Equal, new Guid(userId)); // Trim to remove leading/trailing spaces

                EntityCollection userEntities = serviceSystemAccount.RetrieveMultiple(query);

                if (userEntities.Entities.Count == 1)
                {
                    Entity userEntity = userEntities.Entities[0];
                    EntityReference userReference = userEntity.ToEntityReference();
                    userReferences.Add(userReference);
                }
            }
            return userReferences;
        }
    }

    public class QueueHelperClass
    {
        public static string GetQueueEmailAddress(IOrganizationService service, Guid queueId)
        {
            string strEmail = string.Empty;
            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "queue",
                ColumnSet = new ColumnSet("emailaddress"),

                Criteria =
                {
                     Conditions =
                     {
                        new ConditionExpression("queueid",ConditionOperator.Equal,queueId)
                     },
                }
            };

            EntityCollection entQueueColl = service.RetrieveMultiple(queryExpression);
            if (entQueueColl != null)
            {
                Entity entQueue = entQueueColl.Entities.FirstOrDefault();
                if (entQueue != null && entQueue.Contains("emailaddress"))
                {
                    strEmail = entQueue.GetAttributeValue<string>("emailaddress");
                }
            }
            return strEmail;
        }
    }

    public class ContactHelperClass
    {
        public static string GetContactEmail(IOrganizationService service, ITracingService logger, Guid contactId)
        {
            string response = null;
            logger.Trace("getContactEmail " + contactId);

            Entity contact;
            string fetchQry = $@"
                                 <fetch top='1'>
                                  <entity name = 'contact' >
                                    <attribute name='emailaddress1' />
                                    <filter>
                                      <condition attribute='contactid' operator='eq' value='{contactId}' />
                                    </filter>
                                  </entity>
                                </fetch>
                                ";
            FetchXmlToQueryExpressionRequest conversionRequest = new FetchXmlToQueryExpressionRequest
            {
                FetchXml = fetchQry
            };

            FetchXmlToQueryExpressionResponse conversionResponse = (FetchXmlToQueryExpressionResponse)service.Execute(conversionRequest);
            QueryExpression queryExpression = conversionResponse.Query;
            EntityCollection contacts = service.RetrieveMultiple(queryExpression);
            if (contacts.Entities.Count > 0)
            {
                contact = contacts.Entities.FirstOrDefault();
                if (contact.Attributes.Contains("emailaddress1") && contact.Attributes["emailaddress1"] != null)
                {
                    response = contact.GetAttributeValue<string>("emailaddress1");
                }
            }

            return response;
        }
        public static bool CheckContactHasEmail(IOrganizationService service, ITracingService logger, Guid partyGuid, string entityType)
        {
            bool response = true;
            if (entityType.ToLower() == "contact")
            {
                string contactEmail = GetContactEmail(service, logger, partyGuid);
                if (string.IsNullOrEmpty(contactEmail))
                {
                    logger.Trace($"contact record - {partyGuid} doesn't have email address, so NOT adding to distro list");
                    response = false;
                }
            }
            return response;
        }
        public static List<EntityReference> GetContactReferences(IOrganizationService serviceSystemAccount, List<string> contactIds)
        {
            // Create a list to store the EntityReferences of the teams
            List<EntityReference> contactReferences = new List<EntityReference>();

            // Retrieve EntityReferences for each team based on their names
            foreach (string contactId in contactIds)
            {
                QueryExpression query = new QueryExpression("contact")
                {
                    ColumnSet = new ColumnSet("contactid")
                };
                query.Criteria.AddCondition("contactid", ConditionOperator.Equal, new Guid(contactId)); // Trim to remove leading/trailing spaces

                EntityCollection contactEntities = serviceSystemAccount.RetrieveMultiple(query);

                if (contactEntities.Entities.Count == 1)
                {
                    Entity contactEntity = contactEntities.Entities[0];
                    EntityReference contactReference = contactEntity.ToEntityReference();
                    contactReferences.Add(contactReference);
                }
            }
            return contactReferences;
        }

    }

    public class TriggerAttributeMappingHelperClass
    {
        public static EntityCollection GetEntityAttributeMappingInfo(IOrganizationService service, string entityName, string attributeName, Entity triggerDef)
        {
            if (triggerDef != null)
            {
                QueryExpression queryExpression = new QueryExpression()
                {
                    EntityName = "pcx_triggerentityattributemapping",
                    ColumnSet = new ColumnSet("pcx_entityname", "pcx_attributename", "pcx_attributevalue", "pcx_operator", "pcx_triggerdefinitionid", "pcx_templateid", "pcx_distributionlistid", "pcx_attributebeforevalue", "pcx_operatorforbeforevalue", "pcx_checkprevalpostvalmatch"),

                    Criteria =
                {
                        Filters =
                        {
                            new FilterExpression
                            {
                                FilterOperator = LogicalOperator.And,
                                Conditions =
                                {
                                    new ConditionExpression("pcx_entityname",ConditionOperator.Equal,entityName),
                                    new ConditionExpression("pcx_attributename",ConditionOperator.Equal,attributeName),
                                    new ConditionExpression("pcx_triggerdefinitionid",ConditionOperator.Equal,triggerDef.Id),
                                    new ConditionExpression("statecode",ConditionOperator.Equal,0),
                                },
                            },
                        }
                }
                };

                EntityCollection entCollAttributeMappingInfo = service.RetrieveMultiple(queryExpression);
                return entCollAttributeMappingInfo;
            }
            return null;
        }

    }

    public class AttributeHelperClass
    {
        public static string GetAttributeValueBasedOnType(IOrganizationService serviceSystemAccount, IOrganizationService service, ITracingService logger, Entity entity, Entity postImage, string type, string attributeName, bool returnValueAsText, bool displayInTemplate = false)
        {
            string attributeValue = string.Empty;
            logger.Trace($"type : {type}");
            switch (type.ToLower())
            {
                case "string":
                    attributeValue = GetStringFieldValue(attributeName, entity);
                    break;
                case "entityreference":

                    EntityReference entRef;
                    entRef = postImage != null ? GetEntityReference(attributeName, postImage) : GetEntityReference(attributeName, entity);
                    if (entRef != null)
                    {
                        attributeValue = returnValueAsText ? entRef.Name : entRef.Id.ToString();
                    }
                    logger.Trace($"Attribute Value-- {attributeValue} -- AttributeName-- {attributeName} ");
                    break;
                case "datetime":

                    if (displayInTemplate)
                    {
                        DateTime dt = DateTimeHelperClass.GetDateTimeValueUTC(logger, entity, attributeName, null);
                        attributeValue = DateTimeHelperClass.GetDateTimeValue(service, logger, entity.LogicalName, attributeName, dt);
                    }
                    else
                    {
                        DateTime dt = DateTimeHelperClass.GetDateTimeValue(serviceSystemAccount, logger, entity, attributeName, null);
                        if (dt != null && dt > DateTime.MinValue)
                        {
                            attributeValue = dt.ToShortDateString();// + ":" + dt.ToShortTimeString();
                        }
                        logger.Trace($"Attribute Value-- {attributeValue} -- AttributeName-- {attributeName} ");
                    }
                    break;
                case "guid":
                    Guid fldGuidAfterVal = GetGuidValue(logger, entity, attributeName);
                    logger.Trace($"Field Value : {fldGuidAfterVal}");
                    attributeValue = fldGuidAfterVal.ToString();
                    break;
                case "optionsetvalue":
                    int fldOptionSetAfterVal = GetOptionSetValue(entity, attributeName);
                    if (fldOptionSetAfterVal > 0)
                    {
                        attributeValue = returnValueAsText
                            ? GetOptionSetTextUsingValue(service, entity.LogicalName, attributeName, fldOptionSetAfterVal)
                            : fldOptionSetAfterVal.ToString();
                    }
                    break;
                case "boolean":
                    attributeValue = Convert.ToString(GetTwoOptionsFieldValue(entity, attributeName));
                    break;
                case "optionsetvaluecollection":
                    attributeValue = GetMultiselectOptionSetValue(service, entity, attributeName, returnValueAsText);
                    break;
                case "int32":
                    attributeValue = GetFieldValueAsString(attributeName, entity, "int32");
                    break;
                case "decimal":
                    attributeValue = GetFieldValueAsString(attributeName, entity, "decimal");
                    break;
                case "double":
                    attributeValue = GetFieldValueAsString(attributeName, entity, "double");
                    break;
                case "money":
                    attributeValue = GetFieldValueAsString(attributeName, entity, "money");
                    break;
                case "aliasedvalue":
                    AliasedValue al = GetAliasedValue(attributeName, entity);
                    logger.Trace($"AliasedValue {al.Value}");
                    logger.Trace($"type {al.Value.GetType().Name}");
                    logger.Trace($"EntityLogicalname {al.EntityLogicalName}");

                    if (al.Value.ToString().Equals("Microsoft.Xrm.Sdk.OptionSetValue"))
                    {
                        int opVal = ((OptionSetValue)al.Value).Value;
                        if (opVal > 0)
                        {
                            int i = attributeName.IndexOf(".");
                            if (i > 0)
                            {
                                attributeName = attributeName.Substring(i + 1);
                            }

                            attributeValue = returnValueAsText
                                ? GetOptionSetTextUsingValue(service, al.EntityLogicalName, attributeName, opVal)
                                : opVal.ToString();
                        }
                    }
                    else if (al.Value.ToString().Equals("Microsoft.Xrm.Sdk.OptionSetValueCollection"))
                    {
                        int i = attributeName.Contains(".") ? attributeName.IndexOf(".") : 0;
                        if (i > 0)
                        {
                            attributeName = attributeName.Substring(i + 1);
                        }

                        OptionSetValueCollection optCol = (OptionSetValueCollection)al.Value;
                        RetrieveAttributeResponse retrieveAttributeResponse = null; // caching the metadata call
                        foreach (OptionSetValue osv in optCol)
                        {
                            if (returnValueAsText)
                            {
                                attributeValue += GetOptionSetTextUsingValue(service, al.EntityLogicalName, attributeName, osv.Value, ref retrieveAttributeResponse) + ",";
                            }
                            else
                            {
                                attributeValue += osv.Value + ",";
                            }
                        }
                        attributeValue = attributeValue.Contains(",") ? attributeValue.TrimEnd(',') : attributeValue;
                    }
                    else if (al.Value.ToString().Equals("Microsoft.Xrm.Sdk.EntityReference"))
                    {
                        string fldType = al.Value.GetType().Name;
                        logger.Trace($"fldType {fldType}");
                        attributeValue = GetAttributeValueBasedOnType(serviceSystemAccount, service, logger, entity, entity, fldType, attributeName, returnValueAsText, displayInTemplate);
                    }
                    else if (al.Value.GetType().Name.Equals("DateTime"))
                    {
                        int i = attributeName.Contains(".") ? attributeName.IndexOf(".") : 0;
                        if (i > 0)
                        {
                            attributeName = attributeName.Substring(i + 1);
                        }

                        DateTime dt = (DateTime)al.Value;
                        attributeValue = DateTimeHelperClass.GetDateTimeValue(service, logger, al.EntityLogicalName, attributeName, dt);

                    }
                    else
                    {
                        attributeValue = al.Value.ToString();
                    }
                    break;

                default:
                    break;
            }

            return attributeValue;
        }
        public static string GetAttributeType(ITracingService logger, Entity entity, string attributeName, Entity preImage = null)
        {
            string response = string.Empty;
            if (entity.Contains(attributeName) && entity.Attributes[attributeName] != null)
            {
                response = entity.Attributes[attributeName].GetType().Name;
                logger.Trace($"Attribute Name : {attributeName}  Attribute type : {response}");
            }
            else if (preImage != null)
            {
                if (preImage.Contains(attributeName) && preImage.Attributes[attributeName] != null)

                {
                    response = preImage.Attributes[attributeName].GetType().Name;
                    logger.Trace($"Attribute Name : {attributeName}  Attribute type : {response}");
                }
            }
            return response;
        }


        public static bool IsGuid(string inputGuid)
        {
            bool response = inputGuid != Guid.Empty.ToString() && Guid.TryParse(inputGuid, out _);
            return response;
        }
        public static bool GetTwoOptionsFieldValue(Entity entity, string fieldName)
        {
            bool response = false;
            if (entity.Attributes.Contains(fieldName)) // && entity.Attributes[fieldName] != null)
            {
                response = entity.GetAttributeValue<bool>(fieldName);
            }

            return response;
        }
        public static string GetStringFieldValue(string fieldName, Entity entity)
        {
            string response = null;
            if (entity.Attributes.Contains(fieldName)) // && entity.Attributes[fieldName] != null)
            {
                response = entity.GetAttributeValue<string>(fieldName);
            }

            return response;
        }
        public static string GetFieldValueAsString(string attributeName, Entity entity, string fieldType)
        {
            string attributeValue = null;
            if (entity.Attributes.Contains(attributeName) && entity.Attributes[attributeName] != null)
            {
                switch (fieldType)
                {
                    case "int32":
                        attributeValue = Convert.ToString(entity.GetAttributeValue<Int32>(attributeName));
                        break;
                    case "decimal":
                        attributeValue = Convert.ToString(entity.GetAttributeValue<decimal>(attributeName));
                        break;
                    case "double":
                        attributeValue = Convert.ToString(entity.GetAttributeValue<double>(attributeName));
                        break;
                    case "money":
                        attributeValue = Convert.ToString(entity.GetAttributeValue<Money>(attributeName).Value);
                        break;
                    default:
                        break;
                }
            }
            return attributeValue;
        }
        public static EntityReference GetEntityReference(string fieldName, Entity entity)
        {
            //logger.Trace("GetEntityReference");
            EntityReference response = null;
            if (fieldName.Contains("."))
            {
                // logger.Trace($"fieldname {fieldName}");
                AliasedValue temp = GetAliasedValue(fieldName, entity);
                //logger.Trace($"Aliased Value {temp.Value}");
                return (EntityReference)temp.Value;
            }
            if (entity.Attributes.Contains(fieldName))// && entity.Attributes[fieldName] != null)
            {
                response = entity.GetAttributeValue<EntityReference>(fieldName);
            }

            return response;
        }
        public static AliasedValue GetAliasedValue(string fieldName, Entity entity)
        {
            AliasedValue response = null;
            if (entity.Attributes.Contains(fieldName))// && entity.Attributes[fieldName] != null)
            {
                response = entity.GetAttributeValue<AliasedValue>(fieldName);
            }

            return response;
        }

        public static Guid GetEntityReferenceId(string fieldName, Entity entity)
        {
            Guid response = Guid.Empty;
            if (entity.Attributes.Contains(fieldName))// && entity.Attributes[fieldName] != null)
            {
                EntityReference entRef = entity.GetAttributeValue<EntityReference>(fieldName);
                if (entRef != null)
                {
                    response = entRef.Id;
                }
            }

            return response;
        }
        public static string GetStringFieldValue(string fieldName, Entity entity, Entity preImage = null)
        {
            string response = null;
            if (entity.Attributes.Contains(fieldName))// && entity.Attributes[fieldName] != null)
            {
                response = entity.GetAttributeValue<string>(fieldName);
            }
            else if (preImage != null)
            {
                if (preImage.Attributes.Contains(fieldName))// && preImage.Attributes[fieldName] != null)
                {
                    response = preImage.GetAttributeValue<string>(fieldName);
                }
            }
            return response;
        }

        public static int GetOptionSetValue(Entity entity, string fieldName, Entity PreImage = null, bool isAlias = false)
        {
            int response = 0;
            if (isAlias)
            {

            }
            if (entity.Attributes.Contains(fieldName) && entity.Attributes[fieldName] != null)
            {
                response = entity.GetAttributeValue<OptionSetValue>(fieldName).Value;
            }
            else if (PreImage != null)
            {
                if (PreImage.Attributes.Contains(fieldName) && PreImage.Attributes[fieldName] != null)
                {
                    response = PreImage.GetAttributeValue<OptionSetValue>(fieldName).Value;
                }
            }
            return response;
        }
        public static string GetMultiselectOptionSetValue(IOrganizationService service, Entity entity, string attributeName, bool returnValueAsText)
        {
            string attributeValue = string.Empty;
            if (entity.Attributes.Contains(attributeName) && entity.Attributes[attributeName] != null)
            {
                OptionSetValueCollection fldOptionSetCollAfterVal = entity.GetAttributeValue<OptionSetValueCollection>(attributeName);
                RetrieveAttributeResponse metadata = null; // caching the metadata response for efficiency
                foreach (OptionSetValue osv in fldOptionSetCollAfterVal)
                {
                    if (returnValueAsText)
                    {
                        attributeValue += GetOptionSetTextUsingValue(service, entity.LogicalName, attributeName, osv.Value, ref metadata) + ",";
                    }
                    else
                    {
                        attributeValue += osv.Value + ",";
                    }
                }
            }
            attributeValue = attributeValue.TrimEnd(',');
            return attributeValue;
        }
        public static Guid GetUserFieldGuid(ITracingService logger, Entity entity, string fieldName, Entity PreImage)
        {
            Guid response = Guid.Empty;
            try
            {
                if (entity.Attributes.Contains(fieldName))// && entity.Attributes[fieldName] != null)
                {
                    EntityReference usr = entity.GetAttributeValue<EntityReference>(fieldName);
                    return usr.Id;

                }
                else if (PreImage != null)
                {
                    if (PreImage.Attributes.Contains(fieldName))// && PreImage.Attributes[fieldName] != null)
                    {
                        logger.Trace("GetUserFieldGuid Pre: " + PreImage.GetAttributeValue<string>(fieldName));
                        EntityReference usr = PreImage.GetAttributeValue<EntityReference>(fieldName);
                        response = usr.Id;
                    }
                }
            }
            catch (Exception ex) // Don't return like for this generic exception
            {
                logger.Trace(ex.Message);
                //response = Guid.Empty;
            }

            return response;
        }
        public static string GetOptionSetTextUsingValue(IOrganizationService service, string entityName, string fieldName, int optionSetValue)
        {
            // the calling method does not with to retain the metadata, provide a discard variable
            RetrieveAttributeResponse _ = null;
            return GetOptionSetTextUsingValue(service, entityName, fieldName, optionSetValue, ref _);
        }
        public static string GetOptionSetTextUsingValue(IOrganizationService service, string entityName, string fieldName, int optionSetValue, ref RetrieveAttributeResponse attResponse)
        {
            if (attResponse == null)
            {
                RetrieveAttributeRequest attReq = new RetrieveAttributeRequest
                {
                    EntityLogicalName = entityName,
                    LogicalName = fieldName,
                    RetrieveAsIfPublished = true
                };

                attResponse = (RetrieveAttributeResponse)service.Execute(attReq);
            }

            EnumAttributeMetadata attMetadata = (EnumAttributeMetadata)attResponse.AttributeMetadata;
            return attMetadata.OptionSet.Options.FirstOrDefault(x => x.Value == optionSetValue).Label.UserLocalizedLabel.Label;

        }

        public static Guid GetGuidValue(ITracingService logger, Entity entity, string fieldName, Entity PreImage = null)
        {
            Guid response = Guid.Empty;
            if (entity.Attributes.Contains(fieldName))// && entity.Attributes[fieldName] != null)
            {
                logger.Trace("entity" + fieldName);
                response = entity.GetAttributeValue<Guid>(fieldName);
            }
            else if (PreImage != null)
            {
                logger.Trace("preimage : " + fieldName);
                if (PreImage.Attributes.Contains(fieldName))// && PreImage.Attributes[fieldName] != null)
                {
                    response = PreImage.GetAttributeValue<Guid>(fieldName);
                }
            }
            return response;
        }
    }

    public class TriggerDefinitionHelperClass
    {
        public static Entity GetPluginTriggeredEntityInfo(IOrganizationService service, ITracingService logger, List<string> strFilterAttributes, Guid entityId, string entityName, string keyColumnName)
        {
            EntityMetadata entityMetadata = MetaDataHelperClass.GetMetaData(service, entityName);
            bool exist = MetaDataHelperClass.CheckMetaDataAttrbExist(logger, entityMetadata, "regardingobjectid");
            if (exist)
            {
                strFilterAttributes.Add("regardingobjectid");
            }

            Entity entityInfo = null;
            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = entityName,
                ColumnSet = new ColumnSet(strFilterAttributes.ToArray()),

                Criteria =
                {
                        Filters =
                        {
                            new FilterExpression
                            {
                                FilterOperator = LogicalOperator.And,
                                Conditions =
                                {
                                   new ConditionExpression(keyColumnName,ConditionOperator.Equal,entityId),
                                },
                            },
                        }
                }
            };


            EntityCollection entityInfoColl = service.RetrieveMultiple(queryExpression);
            if (entityInfoColl != null)
            {
                if (entityInfoColl.Entities.Count > 0)
                {
                    entityInfo = entityInfoColl.Entities[0];
                }
            }

            return entityInfo;
        }
        public static Entity GetTriggerDefinitionEntryById(IOrganizationService service, Guid triggerDefId)
        {
            Entity triggerDefEntity = null;
            QueryExpression queryExpression = new QueryExpression()
            {

                EntityName = "pcx_triggerdefinition",
                ColumnSet = new ColumnSet("pcx_triggerfields", "pcx_entityname", "pcx_stepname", "pcx_stepid", "pcx_templateid", "pcx_distributionlistid", "pcx_environmentvariabledefinitionid"),
                Criteria =
                                    {
                                        Conditions =
                                        {
                                            new ConditionExpression("pcx_triggerdefinitionid",ConditionOperator.Equal,triggerDefId)
                                        }
                                    }
            };
            EntityCollection triggerDefEntities = service.RetrieveMultiple(queryExpression);
            if (triggerDefEntities != null)
            {
                if (triggerDefEntities.Entities.Count > 0)
                {
                    triggerDefEntity = triggerDefEntities.Entities.FirstOrDefault();
                }
            }
            return triggerDefEntity;

        }
        public static EntityCollection GetTriggerDefinitionInfo(IOrganizationService service, Guid stepId)
        {
            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "pcx_triggerdefinition",
                ColumnSet = new ColumnSet("pcx_name", "pcx_entityname", "pcx_stepid", "pcx_triggerfields", "pcx_templateid", "pcx_triggerdefinitionid", "pcx_distributionlistid", "pcx_activityassociationmappingid", "pcx_environmentvariabledefinitionid", "pcx_filterfetch"),

                Criteria =
                {
                        Filters =
                        {
                            new FilterExpression
                            {
                                FilterOperator = LogicalOperator.And,
                                Conditions =
                                {
                                    new ConditionExpression("pcx_stepid",ConditionOperator.Equal,stepId.ToString()),
                                    new ConditionExpression("statecode",ConditionOperator.Equal,0),

                                },
                            },
                        }
                }

            };
            EntityCollection triggerDefInfo = service.RetrieveMultiple(queryExpression);
            return triggerDefInfo;
        }
        public static EntityCollection GetTriggerDefinitionInfo(IOrganizationService service, string entityName, string stepName)
        {
            int stepId = 0;
            if (stepName.ToLower().Equals("delete"))
            {
                stepId = TriggerDefStepName.tiggerDefinitionStepNameDeleteVal;
            }
            else if (stepName.ToLower().Equals("update"))
            {
                stepId = TriggerDefStepName.tiggerDefinitionStepNameUpdateVal;
            }
            else if (stepName.ToLower().Equals("create"))
            {
                stepId = TriggerDefStepName.tiggerDefinitionStepNameCreateVal;
            }

            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "pcx_triggerdefinition",
                ColumnSet = new ColumnSet("pcx_name", "pcx_entityname", "pcx_stepid", "pcx_triggerfields", "pcx_templateid", "pcx_triggerdefinitionid", "pcx_distributionlistid", "pcx_activityassociationmappingid", "pcx_environmentvariabledefinitionid", "pcx_filterfetch"),

                Criteria =
                {
                        Filters =
                        {
                            new FilterExpression
                            {
                                FilterOperator = LogicalOperator.And,
                                Conditions =
                                {
                                    new ConditionExpression("pcx_entityname",ConditionOperator.Equal,entityName),
                                    new ConditionExpression("pcx_stepname",ConditionOperator.Equal,stepId),
                                    new ConditionExpression("statecode",ConditionOperator.Equal,0),

                                },
                            },
                        }
                }

            };
            EntityCollection triggerDefInfo = service.RetrieveMultiple(queryExpression);
            return triggerDefInfo;
        }
        public static EntityCollection GetTriggerDefinitionInfoExcludeCurrent(IOrganizationService service, Guid stepId, Guid entityId)
        {
            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "pcx_triggerdefinition",
                ColumnSet = new ColumnSet("pcx_name", "pcx_entityname", "pcx_stepid", "pcx_triggerfields", "pcx_templateid", "pcx_triggerdefinitionid", "pcx_distributionlistid", "pcx_activityassociationmappingid", "pcx_environmentvariabledefinitionid", "pcx_filterfetch"),

                Criteria =
                {
                        Filters =
                        {
                            new FilterExpression
                            {
                                FilterOperator = LogicalOperator.And,
                                Conditions =
                                {
                                    new ConditionExpression("pcx_stepid",ConditionOperator.Equal,stepId.ToString()),
                                    new ConditionExpression("statecode",ConditionOperator.Equal,0),
                                    new ConditionExpression("pcx_triggerdefinitionid",ConditionOperator.NotEqual,entityId),
                                },
                            },
                        }
                }

            };
            EntityCollection triggerDefInfo = service.RetrieveMultiple(queryExpression);
            return triggerDefInfo;
        }

    }

    public class MessageHelperClass
    {
        public static void UpdateMessageRecordException(IOrganizationService service, ITracingService logger, Guid MessageGuid, string excepMsg)
        {
            logger.Trace($"Begin - UpdateMessageRecordException {excepMsg}");
            Entity updatedEntity = new Entity("pcx_messages")
            {
                Id = MessageGuid
            };
            updatedEntity["pcx_exception"] = excepMsg;
            service.Update(updatedEntity);
            logger.Trace($"End - UpdateMessageRecordException {MessageGuid}");
        }
        public static Entity GetMessageInfo(IOrganizationService service, Guid MessageGuid)
        {
            Entity entityMsg = null;


            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "pcx_messages",
                ColumnSet = new ColumnSet("pcx_entityid", "pcx_entityname", "pcx_templateid", "pcx_distributionlistid", "pcx_triggerdefinitionid", "pcx_changelog", "pcx_activityassociationmappingid", "pcx_environmentvariabledefinitionid"),

                Criteria =
                                    {
                                        Conditions =
                                        {
                                            new ConditionExpression("pcx_messagesid",ConditionOperator.Equal,MessageGuid)
                                        }
                                    }
            };
            EntityCollection entityMsgColl = service.RetrieveMultiple(queryExpression);
            if (entityMsgColl != null)
            {
                if (entityMsgColl.Entities.Count > 0)
                {
                    entityMsg = entityMsgColl.Entities[0];
                }
            }

            return entityMsg;
        }
        public static Guid GetMessageIdFromContextParams(ITracingService logger, IPluginExecutionContext context)
        {
            Guid messageId = Guid.Empty;
            if (context.InputParameters.Contains("pcx_messageid") && context.InputParameters["pcx_messageid"] != null)
            {
                messageId = new Guid(context.InputParameters["pcx_messageid"].ToString());
                logger.Trace($"messageId : {messageId}");
            }
            else
            {
                logger.Trace($"{messageId} is empty");

            }
            return messageId;
        }
        public static void GetMessageEntityInfo(IOrganizationService service, ITracingService logger, Guid messageId, string fieldNameTempOrDistb, string fieldNameEnvVar, out Guid entityId,
                                                 out string entityName, out Entity entMessage, out Guid templateId, out Guid envVarDefId)
        {
            entityName = "";
            entityId = Guid.Empty;
            templateId = Guid.Empty;
            envVarDefId = Guid.Empty;
            entMessage = null;

            if (messageId != Guid.Empty)
            {
                entMessage = GetMessageInfo(service, messageId);


                if (entMessage != null)
                {
                    entityId = new Guid(AttributeHelperClass.GetStringFieldValue("pcx_entityid", entMessage));
                    entityName = AttributeHelperClass.GetStringFieldValue("pcx_entityname", entMessage);
                    templateId = AttributeHelperClass.GetEntityReferenceId(fieldNameTempOrDistb, entMessage);
                    envVarDefId = AttributeHelperClass.GetEntityReferenceId(fieldNameEnvVar, entMessage);
                }
                else
                {
                    logger.Trace($"{messageId} -- Message record not found!");
                }
            }
        }

        public static void GetMessageEntityInfo(IOrganizationService service, ITracingService logger, Guid messageId, string fieldName, out Guid entityId,
                                                 out string entityName, out Entity entMessage, out Guid templateId)
        {
            entityName = "";
            entityId = Guid.Empty;
            templateId = Guid.Empty;
            entMessage = null;

            if (messageId != Guid.Empty)
            {
                entMessage = GetMessageInfo(service, messageId);


                if (entMessage != null)
                {
                    entityId = new Guid(AttributeHelperClass.GetStringFieldValue("pcx_entityid", entMessage));
                    entityName = AttributeHelperClass.GetStringFieldValue("pcx_entityname", entMessage);
                    templateId = AttributeHelperClass.GetEntityReferenceId(fieldName, entMessage);
                }
                else
                {
                    logger.Trace($"{messageId} -- Message record not found!");
                }
            }
        }

    }

    public class DateTimeHelperClass
    {
        public static string GetDateTimeValue(IOrganizationService service, ITracingService logger, string entityName, string fieldName, DateTime retrievedFieldValue)
        {
            string retrievedFieldConvertedValue;
            RetrieveAttributeRequest attReq = new RetrieveAttributeRequest
            {
                EntityLogicalName = entityName,
                LogicalName = fieldName,
                RetrieveAsIfPublished = true
            };
            RetrieveAttributeResponse attResponse = (RetrieveAttributeResponse)service.Execute(attReq);
            DateTimeAttributeMetadata dateTimeAttributeMetadata = (DateTimeAttributeMetadata)attResponse.AttributeMetadata;
            if (dateTimeAttributeMetadata.DateTimeBehavior == DateTimeBehavior.TimeZoneIndependent)
            {
                DateTime dateTimeValue = retrievedFieldValue;
                retrievedFieldConvertedValue = DateFormat(dateTimeAttributeMetadata, dateTimeValue, "");
            }
            else if (dateTimeAttributeMetadata.DateTimeBehavior == DateTimeBehavior.UserLocal)
            {

                DateTime? dateTimeValue = GetLocalTime(service, logger, retrievedFieldValue, 35);
                retrievedFieldConvertedValue = DateFormat(dateTimeAttributeMetadata, dateTimeValue.Value, " " + "EST");
                //GetCurrentUserTimeZoneString(logger, service));
            }
            else if (dateTimeAttributeMetadata.DateTimeBehavior == DateTimeBehavior.DateOnly)
            {
                DateTime dateTimeValue = retrievedFieldValue;
                retrievedFieldConvertedValue = DateFormat(dateTimeAttributeMetadata, dateTimeValue, "");
            }
            else
            {
                DateTime? dateTimeValue = GetLocalTime(service, logger, retrievedFieldValue, 35);
                retrievedFieldConvertedValue = DateFormat(dateTimeAttributeMetadata, dateTimeValue.Value, " " + "EST");
                //'GetCurrentUserTimeZoneString(logger, service));
            }
            return retrievedFieldConvertedValue;
        }
        private static string DateFormat(DateTimeAttributeMetadata dateTimeAttributeMetadata, DateTime dateTimeValue, string suffix)
        {
            string retrievedFieldConvertedValue;
            if (dateTimeAttributeMetadata.Format == DateTimeFormat.DateOnly)
            {
                retrievedFieldConvertedValue = dateTimeValue.ToShortDateString();
            }
            else
            {
                retrievedFieldConvertedValue = dateTimeValue.ToString("g") + suffix;
            }


            return retrievedFieldConvertedValue;
        }
        public static DateTime GetDateTimeValue(IOrganizationService service, ITracingService logger, Entity entity, string fieldName, Entity PreImage)
        {
            DateTime response = DateTime.MinValue;
            if (entity.Attributes.Contains(fieldName) && entity.GetAttributeValue<DateTime>(fieldName) > DateTime.MinValue)
            {
                logger.Trace("getting date value : " + fieldName);
                response = entity.GetAttributeValue<DateTime>(fieldName);
            }
            else if (PreImage != null)
            {
                if (PreImage.Attributes.Contains(fieldName) && PreImage.GetAttributeValue<DateTime>(fieldName) > DateTime.MinValue)
                {
                    logger.Trace("getting date value from PreImage: " + fieldName);
                    response = PreImage.GetAttributeValue<DateTime>(fieldName);
                }
            }
            response = GetLocalTime(service, logger, response, 35);
            return response;
        }
        public static DateTime GetDateTimeValueUTC(ITracingService logger, Entity entity, string fieldName, Entity PreImage)
        {
            DateTime response = DateTime.MinValue;
            if (entity.Attributes.Contains(fieldName) && entity.GetAttributeValue<DateTime>(fieldName) > DateTime.MinValue)
            {
                logger.Trace("getting date value : " + fieldName);
                response = entity.GetAttributeValue<DateTime>(fieldName);
            }
            else if (PreImage != null)
            {
                if (PreImage.Attributes.Contains(fieldName) && PreImage.GetAttributeValue<DateTime>(fieldName) > DateTime.MinValue)
                {
                    logger.Trace("getting date value from PreImage: " + fieldName);
                    response = PreImage.GetAttributeValue<DateTime>(fieldName);
                }
            }
            // response = GetLocalTime(service, logger, response, 35);
            return response;
        }
        public static DateTime GetLocalTime(IOrganizationService service, ITracingService logger, DateTime localtime, int tzc)
        {
            DateTime utc = DateTime.MinValue;
            try
            {
                LocalTimeFromUtcTimeRequest req = new LocalTimeFromUtcTimeRequest
                {
                    TimeZoneCode = tzc,
                    UtcTime = localtime.ToUniversalTime()

                };

                LocalTimeFromUtcTimeResponse response = (LocalTimeFromUtcTimeResponse)service.Execute(req);

                utc = response.LocalTime;

            }
            catch (Exception UTCErr)
            {
                logger.Trace(UTCErr.ToString());

            }
            return utc;
        }
        //public static DateTime? GetLocalTimeFromUTCTime(ITracingService logger, IOrganizationService service, DateTime utcTime)
        //{
        //    int? timeZoneCode = GetCurrentUserTimeZone(logger, service);
        //    if (!timeZoneCode.HasValue)
        //        return null;
        //    LocalTimeFromUtcTimeRequest request = new LocalTimeFromUtcTimeRequest
        //    {
        //        TimeZoneCode = timeZoneCode.Value,
        //        UtcTime = utcTime.ToUniversalTime()
        //    };
        //    LocalTimeFromUtcTimeResponse response = (LocalTimeFromUtcTimeResponse)service.Execute(request);
        //    return response.LocalTime;
        //}
        //public static DateTime? GetLocalEasternTimeFromUTCTime(IOrganizationService service, DateTime utcTime)
        //{
        //    LocalTimeFromUtcTimeRequest request = new LocalTimeFromUtcTimeRequest
        //    {
        //        TimeZoneCode = 40,
        //        UtcTime = utcTime.ToUniversalTime()
        //    };
        //    LocalTimeFromUtcTimeResponse response = (LocalTimeFromUtcTimeResponse)service.Execute(request);
        //    return response.LocalTime;
        //}
        //public static DateTime? GetUTCTimeFromLocalTime(ITracingService logger, IOrganizationService service, DateTime localTime, string currentUserId = null)
        //{
        //    int? timeZoneCode = GetCurrentUserTimeZone(logger, service, currentUserId);
        //    if (!timeZoneCode.HasValue)
        //        return null;
        //    UtcTimeFromLocalTimeRequest request = new UtcTimeFromLocalTimeRequest
        //    {
        //        TimeZoneCode = timeZoneCode.Value,
        //        LocalTime = localTime
        //    };
        //    UtcTimeFromLocalTimeResponse response = (UtcTimeFromLocalTimeResponse)service.Execute(request);
        //    return response.UtcTime;
        //}
        //public static int? GetCurrentUserTimeZone(ITracingService logger, IOrganizationService service, string currentUserId = null)
        //{
        //    logger.Trace("Getting Current User Time Zone");
        //    logger.Trace($"Current UserID: {ConditionOperator.EqualUserId}");

        //    // Instantiate QueryExpression query
        //    QueryExpression query = new QueryExpression("usersettings");
        //    // Add columns to query.ColumnSet
        //    query.ColumnSet.AddColumn("timezonecode");

        //    // Add conditions to query.Criteria
        //    if (!string.IsNullOrEmpty(currentUserId))
        //    {
        //        query.Criteria.AddCondition("systemuserid", ConditionOperator.Equal, new Guid(currentUserId));
        //    }
        //    else
        //    {
        //        query.Criteria.AddCondition("systemuserid", ConditionOperator.EqualUserId);
        //    }
        //    Entity currentUserSettings = service.RetrieveMultiple(query).Entities?.FirstOrDefault();
        //    return (int?)currentUserSettings?.Attributes["timezonecode"];

        //}
        //public static string GetCurrentUserTimeZoneString(ITracingService logger, IOrganizationService service)
        //{

        //    int? timeZoneCode = GetCurrentUserTimeZone(logger, service);
        //    if (!timeZoneCode.HasValue)
        //        return null;
        //    Entity currentUserSettings = service.RetrieveMultiple(
        //        new QueryExpression("timezonedefinition")
        //        {
        //            ColumnSet = new ColumnSet("userinterfacename", "standardname"),
        //            Criteria = new FilterExpression
        //            {
        //                Conditions =

        //                {
        //                    new ConditionExpression("timezonecode", ConditionOperator.Equal,timeZoneCode.Value)
        //                }
        //            }
        //        }).Entities.FirstOrDefault();

        //    return currentUserSettings.Attributes["standardname"].ToString();

        //}
    }

    //TODO need to check why can't use it from option set values class
    public class TriggerDefStepName
    {
        public const int tiggerDefinitionStepNameCreateVal = 396_210_000; // underscores in numeric values are ignored
        public const int tiggerDefinitionStepNameUpdateVal = 396_210_001;
        public const int tiggerDefinitionStepNameDeleteVal = 396_210_002;
    }
    public class MetaDataHelperClass
    {
        public static bool CheckMetaDataExist(ITracingService logger, AttributeMetadata[] metaDataAttrbs, string fieldName)
        {
            bool response = false;
            if (metaDataAttrbs != null)
            {
                foreach (AttributeMetadata a in metaDataAttrbs)
                {
                    // logger.Trace("schema name : " + a.LogicalName + "fieldname: " + fieldName);
                    if (a.LogicalName.Equals(fieldName))
                    {
                        response = true;
                        if (response)
                        {
                            break;
                        }
                    }
                }
                logger.Trace("response for " + fieldName + " " + response);
            }
            return response;
        }
        public static AttributeMetadata[] GetMetaDataAttribs(IOrganizationService service, string entitySchemaName)
        {
            EntityMetadata entityMetaData = GetMetaData(service, entitySchemaName);

            return entityMetaData.Attributes;
        }
        public static EntityMetadata GetMetaData(IOrganizationService service, string entitySchemaName)
        {
            RetrieveEntityRequest retrieveEntityRequest = new RetrieveEntityRequest
            {
                EntityFilters = EntityFilters.All,
                LogicalName = entitySchemaName
            };
            RetrieveEntityResponse retrieveAccountEntityResponse = (RetrieveEntityResponse)service.Execute(retrieveEntityRequest);
            EntityMetadata entityMetaData = retrieveAccountEntityResponse.EntityMetadata;

            return entityMetaData;
        }
        public static bool CheckMetaDataAttrbExist(ITracingService logger, EntityMetadata entityMetadata, string fieldName)
        {
            bool response = false;
            if (entityMetadata != null)
            {
                AttributeMetadata[] attrbMetaData = entityMetadata.Attributes;
                foreach (AttributeMetadata a in attrbMetaData)
                {
                    // logger.Trace("schema name : " + a.LogicalName + "fieldname: " + fieldName);
                    response = a.LogicalName.Equals(fieldName);
                    if (response)
                    {
                        break;
                    }
                }
                logger.Trace(String.Concat("response for ", fieldName, " ", response));
            }
            return response;
        }
        public static string GetEntityKeyColumnName(IOrganizationService service, string entitySchemaName)
        {
            EntityMetadata entityMetaData = GetMetaData(service, entitySchemaName);

            return GetEntityKeyColumnName(entityMetaData);
        }
        public static string GetEntityKeyColumnName(EntityMetadata entityMetaData)
        {
            return entityMetaData?.PrimaryIdAttribute ?? String.Empty;
        }
        public static string GetEntityNameColumnName(IOrganizationService service, string entitySchemaName)
        {
            EntityMetadata entityMetaData = GetMetaData(service, entitySchemaName);
            return GetEntityNameColumnName(entityMetaData);
        }
        public static string GetEntityNameColumnName(EntityMetadata entityMetaData)
        {
            return entityMetaData?.PrimaryNameAttribute ?? String.Empty;
        }

        public static OneToManyRelationshipMetadata[] GetMetaDataRelations(IOrganizationService service, string entitySchemaName)
        {
            EntityMetadata entityMetaData = GetMetaData(service, entitySchemaName);
            return entityMetaData?.OneToManyRelationships;
        }
    }

    public class ActivityAssociationHelperClass
    {
        public static Entity GetActivityAssociationInfo(IOrganizationService service, Guid AssociationMappingGuid)
        {
            Entity entityActivityAssociation = null;
            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "pcx_activityassociationmapping",
                ColumnSet = new ColumnSet("pcx_entityname", "pcx_associateactivitytoparententity", "pcx_parententitylookupcolumnname"),

                Criteria =
                {
                        Filters =
                        {
                            new FilterExpression
                            {
                                FilterOperator = LogicalOperator.And,
                                Conditions =
                                {
                                    new ConditionExpression("pcx_activityassociationmappingid",ConditionOperator.Equal,AssociationMappingGuid),
                                    new ConditionExpression("statecode",ConditionOperator.Equal,0),

                                },
                            },
                        }
                }
            };

            EntityCollection entityActivityAssociationColl = service.RetrieveMultiple(queryExpression);
            if (entityActivityAssociationColl != null)
            {
                if (entityActivityAssociationColl.Entities.Count > 0)
                {
                    entityActivityAssociation = entityActivityAssociationColl.Entities[0];
                }
            }

            return entityActivityAssociation;
        }

    }

    public class TemplateHelperClass
    {
        public static List<string> GetDynamicsFieldsToReplace(ITracingService logger, string subject, string description)
        {
            List<string> lstDynamicFlds = new List<string> { };

            Regex ItemRegex = new Regex(@"{(.*?)}", RegexOptions.Compiled);

            foreach (Match ItemMatch in ItemRegex.Matches(subject))
            {
                if (!ItemMatch.Value.StartsWith("{REG:") && !ItemMatch.Value.StartsWith("{RELATED:") && !ItemMatch.Value.StartsWith("{RELATEDTABLE:"))
                {
                    lstDynamicFlds.Add(ItemMatch.Value);
                }
                logger.Trace("subject : " + ItemMatch.Value);
            }
            foreach (Match ItemMatch in ItemRegex.Matches(description))
            {
                if (!lstDynamicFlds.Contains(ItemMatch.Value))
                {
                    if (!ItemMatch.Value.StartsWith("{REG:") && !ItemMatch.Value.StartsWith("{RELATED:") && !ItemMatch.Value.StartsWith("{RELATEDTABLE:"))
                    {
                        lstDynamicFlds.Add(ItemMatch.Value);
                    }
                    logger.Trace("Description : " + ItemMatch.Value);
                }
            }
            return lstDynamicFlds;
        }
        public static List<string> GetRegardingEntityDynamicsFieldsToReplace(ITracingService logger, string subject, string description)
        {
            List<string> lstDynamicFlds = new List<string> { };

            Regex ItemRegex = new Regex("(?<={REG:)(.*?)(?=})");

            foreach (Match ItemMatch in ItemRegex.Matches(subject))
            {
                lstDynamicFlds.Add(ItemMatch.Value.Replace("{REG:", "").Replace("}", ""));
                logger.Trace("subject : " + ItemMatch.Value);
            }
            foreach (Match ItemMatch in ItemRegex.Matches(description))
            {
                if (!lstDynamicFlds.Contains(ItemMatch.Value))
                {
                    lstDynamicFlds.Add(ItemMatch.Value.Replace("{REG:", "").Replace("}", ""));
                    logger.Trace("Description : " + ItemMatch.Value);
                }
            }
            return lstDynamicFlds;
        }
        public static Entity GetTemplateEntryById(IOrganizationService service, Guid templateId)
        {
            Entity templateEntity = null;
            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "pcx_template",
                ColumnSet = new ColumnSet("pcx_subject", "pcx_description"),
                Criteria =
                {
                    Filters =
                        {
                            new FilterExpression
                            {
                                FilterOperator = LogicalOperator.And,
                                Conditions =
                                                {
                                                   new ConditionExpression("pcx_templateid",ConditionOperator.Equal,templateId),
                                                    new ConditionExpression("statecode",ConditionOperator.Equal,0),

                                                },
                            },
                        }
                }
            };

            EntityCollection templateEntities = service.RetrieveMultiple(queryExpression);
            if (templateEntities != null)
            {
                if (templateEntities.Entities.Count > 0)
                {
                    templateEntity = templateEntities.Entities.FirstOrDefault();
                }
            }
            return templateEntity;

        }

        public static EntityCollection GetTemplateTokens(IOrganizationService service, Guid templateId)
        {
            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "pcx_templatetoken",
                ColumnSet = new ColumnSet("pcx_templateid", "pcx_tokenid"),
                Criteria =
                {
                    Filters =
                        {
                            new FilterExpression
                            {
                                FilterOperator = LogicalOperator.And,
                                Conditions =
                                                {
                                                   new ConditionExpression("pcx_templateid",ConditionOperator.Equal,templateId),
                                                   new ConditionExpression("statecode",ConditionOperator.Equal,0),

                                                },
                            },
                        }
                }
            };

            EntityCollection templateTokenEntities = service.RetrieveMultiple(queryExpression);
            return templateTokenEntities;
        }
        public static Entity GetTokenInfo(IOrganizationService service, Guid tokenId)
        {
            Entity tokenEntity = service.Retrieve("pcx_tokens", tokenId, new ColumnSet("pcx_entityname", "pcx_fetchquery", "pcx_name"));
            return tokenEntity;
        }
        public static EntityCollection GetRelatedTokenTable(IOrganizationService service, Guid tokenId)
        {
            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "pcx_templatetokentable",
                ColumnSet = new ColumnSet("pcx_fielddisplayname", "pcx_fieldschemaname", "pcx_displayaslink", "pcx_tokenid", "pcx_displayorder", "pcx_name"),
                Criteria =
                {
                    Filters =
                            {
                            new FilterExpression
                            {
                                FilterOperator = LogicalOperator.And,
                                Conditions =
                                        {
                                           new ConditionExpression("pcx_tokenid",ConditionOperator.Equal,tokenId),
                                           new ConditionExpression("statecode",ConditionOperator.Equal,0),
                                        },
                            },
                        }
                }
            };
            queryExpression.Orders.Add(new OrderExpression("pcx_displayorder", OrderType.Ascending));
            EntityCollection tokenTableEntities = service.RetrieveMultiple(queryExpression);
            return tokenTableEntities;

        }

    }

    public class EnvironmentVariablesHelperClass
    {
        public static string GetOrganizationUrlFromEnvVar(IOrganizationService service, string envVarName)
        {
            string orgUrl = string.Empty;
            string fetchQry = $@"<fetch>
                              <entity name='environmentvariabledefinition'>
                                <attribute name='schemaname' />
                                <attribute name='defaultvalue' />
                                <attribute name='displayname' />
                                <filter>
                                  <condition attribute='schemaname' operator='eq' value='{envVarName}' />
                                </filter>
                                <link-entity name='environmentvariablevalue' from='environmentvariabledefinitionid' to='environmentvariabledefinitionid' alias='envvarval'>
                                  <attribute name='value' />
                                </link-entity>
                              </entity>
                            </fetch>";
            EntityCollection envVars = FetchHelperClass.ConvertFechtoQueryExpression(service, fetchQry);
            if (envVars != null)
            {
                if (envVars.Entities.Count > 0)
                {
                    Entity entOrgUrl = envVars.Entities.FirstOrDefault();
                    if (entOrgUrl != null)
                    {
                        AliasedValue orgURL = entOrgUrl.GetAttributeValue<AliasedValue>("envvarval.value");
                        orgUrl = orgURL.Value.ToString();
                        if (!string.IsNullOrEmpty(orgUrl))
                        {
                            if (orgUrl.Contains("?appid") && !orgUrl.EndsWith("&"))
                            {
                                orgUrl += "&";
                            }
                            else
                            {
                                if (!orgUrl.EndsWith("?"))
                                {
                                    orgUrl += "?";
                                }
                            }
                        }
                    }
                }
            }
            return orgUrl;
        }

        public static string GetEnvironmentVariableDefName(IOrganizationService service, Guid envVarDefId)
        {
            string envVarName = "";
            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "environmentvariabledefinition",
                ColumnSet = new ColumnSet("schemaname"),
                Criteria =
                {
                    Filters =
                            {
                            new FilterExpression
                            {
                                FilterOperator = LogicalOperator.And,
                                Conditions =
                                        {
                                           new ConditionExpression("environmentvariabledefinitionid",ConditionOperator.Equal,envVarDefId),
                                            new ConditionExpression("statecode",ConditionOperator.Equal,0),

                                        },
                            },
                        }
                }
            };
            EntityCollection envVarEntities = service.RetrieveMultiple(queryExpression);
            if (envVarEntities != null)
            {
                if (envVarEntities.Entities.Count > 0)
                {
                    Entity envVarEntity = envVarEntities.Entities.FirstOrDefault();
                    if (envVarEntity != null)
                    {
                        if (envVarEntity.Contains("schemaname"))
                        {
                            envVarName = envVarEntity.GetAttributeValue<string>("schemaname");
                        }
                    }
                }
            }
            return envVarName;

        }

        public static string GetEnvVar(IOrganizationService service, string envVarName)
        {
            string envVar = string.Empty;
            string fetchQry = $@"<fetch>
                              <entity name='environmentvariabledefinition'>
                                <attribute name='schemaname' />
                                <attribute name='defaultvalue' />
                                <attribute name='displayname' />
                                <filter>
                                  <condition attribute='schemaname' operator='eq' value='{envVarName}' />
                                </filter>
                                <link-entity name='environmentvariablevalue' from='environmentvariabledefinitionid' to='environmentvariabledefinitionid' alias='envvarval'>
                                  <attribute name='value' />
                                </link-entity>
                              </entity>
                            </fetch>";
            EntityCollection envVars = FetchHelperClass.ConvertFechtoQueryExpression(service, fetchQry);
            if (envVars != null)
            {
                if (envVars.Entities.Count > 0)
                {
                    Entity entVarVal = envVars.Entities.FirstOrDefault();
                    if (entVarVal != null)
                    {
                        AliasedValue envVarVal = entVarVal.GetAttributeValue<AliasedValue>("envvarval.value");
                        envVar = envVarVal.Value.ToString();
                    }
                }
            }
            return envVar;
        }

    }

    public class DistributionListHelperClass
    {
        public static string ReplaceDynamicFldsWithVals(IOrganizationService serviceSystemAccount, IOrganizationService service, ITracingService logger, List<string> strFilterAttributes, Entity entity, string fetchQry)
        {
            if (!string.IsNullOrEmpty(fetchQry))
            {
                foreach (string strFilterAttrWithBraces in strFilterAttributes)
                {
                    string strFilterAttr = strFilterAttrWithBraces;
                    logger.Trace($"BEFORE:{strFilterAttr}");
                    strFilterAttr = strFilterAttrWithBraces.Replace("{LOOKUP:", "").Replace("}", "");

                    string type = AttributeHelperClass.GetAttributeType(logger, entity, strFilterAttr);
                    logger.Trace($"Attribute Type: {type}");
                    if (!string.IsNullOrEmpty(type))
                    {
                        string attributeValue = AttributeHelperClass.GetAttributeValueBasedOnType(serviceSystemAccount, service, logger, entity, null, type, strFilterAttr, false);
                        fetchQry = fetchQry.Replace(strFilterAttrWithBraces, attributeValue);
                    }

                }
            }
            else
            {
                logger.Trace("FETCH EMPTY");
            }
            return fetchQry;

        }

        public static Entity GetPluginTriggeredEntityInfo(IOrganizationService service, ITracingService logger, List<string> strFilterAttributes, Guid entityId, string entityName, string keyColumnName)
        {
            List<string> strFldsToRetrieve = new List<string>();
            #region "Checking {PRE: {POST: }"
            foreach (string strFilterAttrWithBraces in strFilterAttributes)
            {
                string str = strFilterAttrWithBraces;
                logger.Trace($"Attribute with braces : {str}");

                if (str.StartsWith("{LOOKUP:"))
                {
                    str = str.Replace("{LOOKUP:", "").Replace("}", "");

                    logger.Trace($"Fields to retrieve : {str}");

                    strFldsToRetrieve.Add(str);
                }
            }
            #endregion
            logger.Trace($"Fields to retrieve count : {strFldsToRetrieve.Count}");
            Entity entityInfo = TriggerDefinitionHelperClass.GetPluginTriggeredEntityInfo(service, logger, strFldsToRetrieve, entityId, entityName, keyColumnName);
            return entityInfo;
        }
        public static List<string> GetDynamicsFieldsToReplace(ITracingService logger, string strFetchQry)
        {

            List<string> lstDynamicFlds = new List<string> { };

            Regex ItemRegex = new Regex(@"{LOOKUP:(.*?)}", RegexOptions.Compiled);
            foreach (Match ItemMatch in ItemRegex.Matches(strFetchQry))
            {
                if (!ItemMatch.Value.StartsWith("{JSON:"))
                {
                    lstDynamicFlds.Add(ItemMatch.Value);
                    logger.Trace($"field to replace : {ItemMatch.Value}");
                }
            }

            return lstDynamicFlds;
        }
        public static List<string> GetDynamicsJSONFieldsToReplace(ITracingService logger, string strFetchQry)
        {

            List<string> lstDynamicFlds = new List<string> { };

            Regex ItemRegex = new Regex(@"{JSON:(.*?)}", RegexOptions.Compiled);
            foreach (Match ItemMatch in ItemRegex.Matches(strFetchQry))
            {
                lstDynamicFlds.Add(ItemMatch.Value);
                logger.Trace($"field to replace : {ItemMatch.Value}");
            }

            return lstDynamicFlds;
        }
        public static Entity GetDistributionEntryById(IOrganizationService service, Guid distributionId)
        {
            Entity distributionEntity = null;
            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "pcx_distributionlist",
                ColumnSet = new ColumnSet("pcx_messagefromuserqueueid", "pcx_fetchquery"),
                Criteria =
                {
                    Filters =
                            {
                            new FilterExpression
                            {
                                FilterOperator = LogicalOperator.And,
                                Conditions =
                                        {
                                           new ConditionExpression("pcx_distributionlistid",ConditionOperator.Equal,distributionId),
                                            new ConditionExpression("statecode",ConditionOperator.Equal,0),

                                        },
                            },
                        }
                }
            };
            EntityCollection distributionEntities = service.RetrieveMultiple(queryExpression);
            if (distributionEntities != null)
            {
                if (distributionEntities.Entities.Count > 0)
                {
                    distributionEntity = distributionEntities.Entities.FirstOrDefault();
                }
            }
            return distributionEntity;

        }
        public static EntityCollection GetRecipients(IOrganizationService service, Guid distributionId)
        {
            QueryExpression queryExpression = new QueryExpression()
            {
                EntityName = "pcx_recipients",
                ColumnSet = new ColumnSet("pcx_name", "pcx_distributionlistid", "pcx_alertrecipientsid", "pcx_recipienttype", "pcx_distributionlistid", "pcx_exclude"),
                Criteria =
                {
                    Filters =
                            {
                            new FilterExpression
                            {
                                FilterOperator = LogicalOperator.And,
                                Conditions =
                                        {
                                           new ConditionExpression("pcx_distributionlistid",ConditionOperator.Equal,distributionId),
                                            new ConditionExpression("statecode",ConditionOperator.Equal,0),
                                        },
                            },
                        }
                }
            };
            EntityCollection recipientsEntities = service.RetrieveMultiple(queryExpression);
            return recipientsEntities;
        }
        public static void AddRecipientToColl(ITracingService logger, string[] strAttrs, Dictionary<string, string> map, Entity ent, List<Recp> recpColl, string strOp)
        {
            foreach (string strAttr in strAttrs)
            {
                if (map.ContainsKey(strAttr))
                {
                    bool exist = map.TryGetValue(strAttr, out string fieldType);
                    logger.Trace($"attribute : {strAttr}  Type :  {fieldType}  --  {exist}");
                    if (exist)
                    {
                        Guid guid = AttributeHelperClass.GetEntityReferenceId(strAttr, ent);
                        if (guid != Guid.Empty)
                        {
                            Recp recp = new Recp(guid, fieldType);
                            recpColl.Add(recp);
                            if (strOp == "|")
                            { break; }
                        }
                    }
                }
            }
        }

    }
    public class DataTableHelperClass

    {
        public static string CreateHtmlTable(DataTable dt)
        {
            if (dt != null)
            {
                if (dt.Rows.Count > 0)
                {

                    StringBuilder sb = new StringBuilder();
                    _ = sb.Append("<table cellpadding='5' cellspacing='0' style='border: 1px solid #ccc;font-size: 9pt;font-family:Arial'>");
                    //Adding HeaderRow.
                    _ = sb.Append("<tr>");
                    foreach (DataColumn column in dt.Columns)
                    {
                        _ = sb.Append("<th style='border: 1px solid #ccc'>" + column.ColumnName + "</th>");
                    }
                    _ = sb.Append("</tr>");

                    foreach (DataRow dr in dt.Rows)
                    {
                        _ = sb.Append("<tr>");
                        foreach (DataColumn column in dt.Columns)
                        {
                            _ = sb.Append("<td style='width:100px;border: 1px solid #ccc'>" + dr[column.ColumnName].ToString() + "</td>");
                        }
                        _ = sb.Append("</tr>");
                    }
                    sb = sb.Append("</table>");
                    return sb.ToString();
                }

            }
            return string.Empty;
        }

    }


    public class Recp
    {
        public Guid RecpId { get; set; }
        public string RecpType { get; set; }
        public Recp(Guid recpId, string type)
        {
            RecpId = recpId;
            RecpType = type;
        }
    }
    public class DistributionListDetails
    {
        public List<Entity> To { get; set; }
        public List<Entity> CC { get; set; }
        public List<Entity> BCC { get; set; }
        public Entity From { get; set; }
        public DistributionListDetails(List<Entity> to, Entity from, List<Entity> cc, List<Entity> bCC)
        {
            To = to;
            From = from;
            CC = cc;
            BCC = bCC;
        }
    }

    public class NullTracer : ITracingService
    {
        public void Trace(string format, params object[] args)
        {
        }
    }
}
