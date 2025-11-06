using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;

namespace DHS.BOOST.D365.Plugins
{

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
    }

    public class AttributeHelperClass
    {
        private const string publisher = "boost";
        //BB todo: ToUpdater() and Disable()

        // Given attribute value for an entity record
        public static T SafeGetAttribute<T>(Entity e, string field)
        {
            return e.Contains(field) ? e.GetAttributeValue<T>(field) : default(T);
        }
        public static bool ContainsAttribute<T>(Entity e, string field)
        {
            return e.Contains(field);
        }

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
        internal class DummyLogger : ITracingService
        {
            public void Trace(string format, params object[] args)
            {
            }
        }
        public static string GetEntityReferenceName(IOrganizationService service, EntityReference lookupRef, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
            logger.Trace($"GetEntityReferenceName for {lookupRef.LogicalName}");
            string refName = null;
            string refNameField = null;

            // lookupRef.Name will likely be null here on Create
            if (lookupRef != null)
            {
                if (!string.IsNullOrEmpty(lookupRef.Name))
                {
                    refName = lookupRef.Name;
                    return refName;
                }
                if (lookupRef.LogicalName.Contains(publisher))
                {
                    refNameField = publisher + "_name";
                }
                else if (lookupRef.LogicalName == "contact" || lookupRef.LogicalName == "systemuser" || lookupRef.LogicalName == "lead")
                {
                    refNameField = "fullname";
                }
                else
                {
                    refNameField =  "name";
                }
                // Retrieve the name
                var entityRef = service.Retrieve(lookupRef.LogicalName, lookupRef.Id, new ColumnSet(refNameField));
                refName = entityRef != null ? entityRef.GetAttributeValue<string>(refNameField) : null;
                logger.Trace($"Retrieved name: {refName}");
            }
            return refName;
        }
    }

    public class EntityHelperClass
    {
        //GENERIC METHOD: retrieve entities of type T by matching a field value.
        public static List<T> RetrieveEntitiesByField<T>(IOrganizationService service, ITracingService logger, string lookupEntityName, string matchFieldName, object matchedValue) where T : Entity, new()
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (string.IsNullOrWhiteSpace(lookupEntityName)) throw new ArgumentException("lookupEntityName is required", nameof(lookupEntityName));
            if (string.IsNullOrWhiteSpace(matchFieldName)) throw new ArgumentException("matchFieldName is required", nameof(matchFieldName));
            var result = new List<T>();
            if (matchedValue == null) return result;

            // Normalize matched value for QueryExpression condition
            object conditionValue = null;

            // Unwrap AliasedValue
            if (matchedValue is AliasedValue aliased)
            {
                matchedValue = aliased.Value;
            }

            if (matchedValue is EntityReference er)
            {
                conditionValue = er.Id;
            }
            else if (matchedValue is OptionSetValue osv)
            {
                conditionValue = osv.Value;
            }
            else if (matchedValue is OptionSetValueCollection) // not directly comparable; return empty
            {
                return result;
            }
            else if (matchedValue is Guid g)
            {
                conditionValue = g;
            }
            else if (matchedValue is DateTime dt)
            {
                conditionValue = dt;
            }
            else if (matchedValue is string s)
            {
                conditionValue = s;
            }
            else if (matchedValue is int || matchedValue is Int32)
            {
                conditionValue = Convert.ToInt32(matchedValue);
            }
            else if (matchedValue is long || matchedValue is Int64)
            {
                conditionValue = Convert.ToInt64(matchedValue);
            }
            else if (matchedValue is bool b)
            {
                conditionValue = b;
            }
            else if (matchedValue is decimal dec)
            {
                conditionValue = dec;
            }
            else if (matchedValue is double dbl)
            {
                conditionValue = dbl;
            }
            else
            {
                // Fallback to ToString comparison
                conditionValue = matchedValue;
            }

            // If still null, return empty
            if (conditionValue == null) return result;

            var results = new List<Entity>();

            var qe = new QueryExpression(lookupEntityName)
            {
                ColumnSet = new ColumnSet(true),
                Criteria = new FilterExpression(),
                PageInfo = new PagingInfo
                {
                    PageNumber = 1,
                    Count = 5000
                }
            };

            // Use equality comparison
            qe.Criteria.AddCondition(new ConditionExpression(matchFieldName, ConditionOperator.Equal, conditionValue));
            qe.Criteria.AddCondition("statecode", ConditionOperator.Equal, 0);// statecode 0 = Active

            EntityCollection page;
            do
            {
                page = service.RetrieveMultiple(qe);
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

            logger.Trace($"Found {results.Count} active for {lookupEntityName} with matched {matchFieldName}");

            return result;
        }

        // -----------------------
        // Generic Disable helpers
        // -----------------------
        /// <summary>
        /// Disable (set state/status) using an EntityReference.
        /// Defaults: stateCode = 1 (Inactive), statusCode = 2 (Inactive) but callers may override.
        /// Uses SetStateRequest.
        /// </summary>
        public static void DisableRecord(IOrganizationService service, ITracingService logger, EntityReference entityRef, int stateCode = 1, int statusCode = 2)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (entityRef == null) throw new ArgumentNullException(nameof(entityRef));

            try
            {
                var req = new SetStateRequest
                {
                    EntityMoniker = entityRef,
                    State = new OptionSetValue(stateCode),
                    Status = new OptionSetValue(statusCode)
                };

                service.Execute(req);
                logger?.Trace($"DisableRecord executed for {entityRef.LogicalName} ({entityRef.Id}) state={stateCode} status={statusCode}");
            }
            catch (Exception ex)
            {
                logger?.Trace($"DisableRecord error for {entityRef?.LogicalName} ({entityRef?.Id}): {ex}");
                throw;
            }
        }

        /// <summary>
        /// Disable (set state/status) using an Entity instance.
        /// </summary>
        public static void DisableRecord(IOrganizationService service, ITracingService logger, Entity entity, int stateCode = 1, int statusCode = 2)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            DisableRecord(service, logger, new EntityReference(entity.LogicalName, entity.Id), stateCode, statusCode);
        }

        /// <summary>
        /// Disable (set state/status) using entity logical name and id.
        /// </summary>
        public static void DisableRecord(IOrganizationService service, ITracingService logger, string entityName, Guid entityId, int stateCode = 1, int statusCode = 2)
        {
            if (string.IsNullOrWhiteSpace(entityName)) throw new ArgumentException(nameof(entityName));
            DisableRecord(service, logger, new EntityReference(entityName, entityId), stateCode, statusCode);
        }

        // Pseudocode / Plan (detailed):
        // 1. Provide two public overloads:
        //    - UpdateEntityAttributeValue(service, logger, Entity entity, string fieldName, object fieldValue)
        //    - UpdateEntityAttributeValue(service, logger, EntityReference entityRef, string fieldName, object fieldValue)
        // 2. Common steps (implemented in a private helper):
        //    a. Determine logical name and id from Entity or EntityReference.
        //    b. Retrieve attribute metadata for the target entity and field using RetrieveAttributeRequest.
        //    c. Inspect AttributeMetadata.AttributeType to determine expected CRM attribute type.
        //    d. Validate the provided fieldValue against expected type:
        //       - Allow exact CLR type matches (string, DateTime, bool, Guid, int, decimal, double).
        //       - For OptionSet (Picklist) allow int or OptionSetValue.
        //       - For Lookup/Customer/Owner require EntityReference (do not accept Guid because logical name of target is required).
        //       - For Money accept decimal or Money.
        //       - For MultiSelectPicklist accept OptionSetValueCollection or IEnumerable<int>.
        //       - If null is provided, allow it (interpreted as clearing the attribute).
        //       - If conversion is reasonable (e.g., numeric types in strings), try Convert and if it fails, throw.
        //    e. Construct an Entity with LogicalName and Id and set the field to the correctly-typed value.
        //    f. Call service.Update(updateEntity).
        //    g. Log actions and throw ArgumentException when types do not match.
        // 3. Error handling:
        //    - If metadata retrieval fails, throw InvalidOperationException with details.
        //    - If value does not match expected attribute type, throw ArgumentException indicating expected vs actual.
        // 4. Keep methods static and placed inside AttributeHelperClass to match existing style.
        // 5. Use SDK types: RetrieveAttributeRequest/Response, AttributeMetadata, OptionSetValue, OptionSetValueCollection, Money, EntityReference.
        //
        // Note: This method enforces type-safety according to CRM metadata. For lookup fields the caller must provide an EntityReference
        // because the target entity logical name is required for a valid lookup value.

        public static void UpdateEntityAttributeValue(IOrganizationService service, ITracingService logger, Entity entity, string fieldName, object fieldValue)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));
            UpdateEntityAttributeValueInternal(service, logger, entity.LogicalName, entity.Id, fieldName, fieldValue);
        }

        public static void UpdateEntityAttributeValue(IOrganizationService service, ITracingService logger, EntityReference entityRef, string fieldName, object fieldValue)
        {
            if (entityRef == null) throw new ArgumentNullException(nameof(entityRef));
            UpdateEntityAttributeValueInternal(service, logger, entityRef.LogicalName, entityRef.Id, fieldName, fieldValue);
        }

        private static void UpdateEntityAttributeValueInternal(IOrganizationService service, ITracingService logger, string entityLogicalName, Guid entityId, string fieldName, object fieldValue)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (string.IsNullOrWhiteSpace(entityLogicalName)) throw new ArgumentException(nameof(entityLogicalName));
            if (string.IsNullOrWhiteSpace(fieldName)) throw new ArgumentException(nameof(fieldName));

            // Retrieve attribute metadata
            RetrieveAttributeRequest attReq = new RetrieveAttributeRequest
            {
                EntityLogicalName = entityLogicalName,
                LogicalName = fieldName,
                RetrieveAsIfPublished = true
            };

            RetrieveAttributeResponse attResponse;
            try
            {
                attResponse = (RetrieveAttributeResponse)service.Execute(attReq);
            }
            catch (Exception ex)
            {
                logger?.Trace($"Failed to retrieve metadata for {entityLogicalName}.{fieldName}: {ex}");
                throw new InvalidOperationException($"Unable to retrieve metadata for field '{fieldName}' on entity '{entityLogicalName}'.", ex);
            }

            if (attResponse == null || attResponse.AttributeMetadata == null)
            {
                throw new InvalidOperationException($"Attribute metadata not found for field '{fieldName}' on entity '{entityLogicalName}'.");
            }

            var metadata = attResponse.AttributeMetadata;
            // Build the value to set based on expected attribute type
            object crmValue = null;

            // Allow null to clear the attribute
            if (fieldValue == null)
            {
                crmValue = null;
            }
            else
            {
                // Some SDKs may not have a specific enum member for MultiSelectPicklist.
                // Detect by name first to avoid compile-time dependency on the enum member.
                string attributeTypeName = metadata.AttributeType.HasValue ? metadata.AttributeType.Value.ToString() : (metadata.AttributeTypeName != null ? metadata.AttributeTypeName.Value : string.Empty);

                if (attributeTypeName.Equals("MultiSelectPicklist", StringComparison.OrdinalIgnoreCase))
                {
                    // Handle multi-select picklist without referencing the enum member directly
                    if (fieldValue is OptionSetValueCollection col) crmValue = col;
                    else if (fieldValue is IEnumerable<int> ints)
                    {
                        var coll = new OptionSetValueCollection();
                        foreach (var v in ints) coll.Add(new OptionSetValue(v));
                        crmValue = coll;
                    }
                    else
                    {
                        throw new ArgumentException($"Field '{fieldName}' is a MultiSelect OptionSet and expects an OptionSetValueCollection or IEnumerable<int>. Provided type: {fieldValue.GetType().Name}.");
                    }
                }
                else
                {
                    // Fallback to switch on enum for other known types.
                    if (!metadata.AttributeType.HasValue)
                    {
                        // If no AttributeType is present, fallback to direct assignment
                        crmValue = fieldValue;
                        logger?.Trace($"Field '{fieldName}': metadata.AttributeType is not set; using fallback assignment for provided CLR type: {fieldValue.GetType().Name}.");
                    }
                    else
                    {
                        switch (metadata.AttributeType.Value)
                        {
                            case AttributeTypeCode.String:
                            case AttributeTypeCode.Memo:
                                if (fieldValue is string s) crmValue = s;
                                else throw new ArgumentException($"Field '{fieldName}' expects a string but value is {fieldValue.GetType().Name}.");
                                break;

                            case AttributeTypeCode.DateTime:
                                if (fieldValue is DateTime dt) crmValue = dt;
                                else if (fieldValue is string st && DateTime.TryParse(st, out DateTime parsedDt)) crmValue = parsedDt;
                                else throw new ArgumentException($"Field '{fieldName}' expects a DateTime but value is {fieldValue.GetType().Name}.");
                                break;

                            case AttributeTypeCode.Lookup:
                            case AttributeTypeCode.Customer:
                            case AttributeTypeCode.Owner:
                                // require EntityReference for lookups; Guid alone is insufficient (missing target logical name)
                                if (fieldValue is EntityReference er) crmValue = er;
                                else throw new ArgumentException($"Field '{fieldName}' is a lookup and requires an EntityReference. Provided type: {fieldValue.GetType().Name}.");
                                break;

                            case AttributeTypeCode.Picklist:
                            case AttributeTypeCode.State:
                            case AttributeTypeCode.Status:
                                if (fieldValue is OptionSetValue osv) crmValue = osv;
                                else if (fieldValue is int i) crmValue = new OptionSetValue(i);
                                else if (fieldValue is string str && int.TryParse(str, out int parsedInt)) crmValue = new OptionSetValue(parsedInt);
                                else throw new ArgumentException($"Field '{fieldName}' is an OptionSet and expects an integer or OptionSetValue. Provided type: {fieldValue.GetType().Name}.");
                                break;

                            case AttributeTypeCode.Boolean:
                                if (fieldValue is bool b) crmValue = b;
                                else if (fieldValue is string bs && bool.TryParse(bs, out bool pb)) crmValue = pb;
                                else throw new ArgumentException($"Field '{fieldName}' expects a boolean but value is {fieldValue.GetType().Name}.");
                                break;

                            case AttributeTypeCode.Integer:
                                if (fieldValue is int ii) crmValue = ii;
                                else if (fieldValue is short sh) crmValue = Convert.ToInt32(sh);
                                else if (fieldValue is long lg) crmValue = Convert.ToInt32(lg);
                                else if (fieldValue is string intsStr && int.TryParse(intsStr, out int pInt)) crmValue = pInt;
                                else throw new ArgumentException($"Field '{fieldName}' expects an integer but value is {fieldValue.GetType().Name}.");
                                break;

                            case AttributeTypeCode.Decimal:
                                if (fieldValue is decimal dec) crmValue = dec;
                                else if (fieldValue is double db) crmValue = Convert.ToDecimal(db);
                                else if (fieldValue is string decStr && decimal.TryParse(decStr, out decimal pDec)) crmValue = pDec;
                                else throw new ArgumentException($"Field '{fieldName}' expects a decimal but value is {fieldValue.GetType().Name}.");
                                break;

                            case AttributeTypeCode.Double:
                                if (fieldValue is double d) crmValue = d;
                                else if (fieldValue is float f) crmValue = Convert.ToDouble(f);
                                else if (fieldValue is string dStr && double.TryParse(dStr, out double pDbl)) crmValue = pDbl;
                                else throw new ArgumentException($"Field '{fieldName}' expects a double but value is {fieldValue.GetType().Name}.");
                                break;

                            case AttributeTypeCode.Money:
                                if (fieldValue is Money m) crmValue = m;
                                else if (fieldValue is decimal decm) crmValue = new Money(decm);
                                else if (fieldValue is double dm) crmValue = new Money(Convert.ToDecimal(dm));
                                else if (fieldValue is string moneyStr && decimal.TryParse(moneyStr, out decimal pMoney)) crmValue = new Money(pMoney);
                                else throw new ArgumentException($"Field '{fieldName}' expects a Money or decimal but value is {fieldValue.GetType().Name}.");
                                break;

                            case AttributeTypeCode.Uniqueidentifier:
                                if (fieldValue is Guid g) crmValue = g;
                                else if (fieldValue is string guidStr && Guid.TryParse(guidStr, out Guid parsedGuid)) crmValue = parsedGuid;
                                else throw new ArgumentException($"Field '{fieldName}' expects a Guid but value is {fieldValue.GetType().Name}.");
                                break;

                            default:
                                // Fallback: allow if the CLR type of the provided value seems acceptable (best-effort)
                                crmValue = fieldValue;
                                logger?.Trace($"Field '{fieldName}': using fallback assignment for metadata type '{metadata.AttributeType}'. Provided CLR type: {fieldValue.GetType().Name}.");
                                break;
                        }
                    }
                }
            }

            // Prepare update entity
            var updateEnt = new Entity(entityLogicalName) { Id = entityId };

            // If crmValue is null -> explicitly clear the attribute by setting to null (CRM accepts this to clear)
            if (crmValue == null)
            {
                // To clear an attribute we can set it to null in the Attributes collection
                updateEnt.Attributes[fieldName] = null;
                logger?.Trace($"Clearing attribute '{fieldName}' on {entityLogicalName} ({entityId}).");
            }
            else
            {
                updateEnt[fieldName] = crmValue;
                logger?.Trace($"Setting attribute '{fieldName}' on {entityLogicalName} ({entityId}) to type {crmValue.GetType().Name}.");
            }

            // Execute update
            try
            {
                service.Update(updateEnt);
                logger?.Trace($"UpdateField completed for {entityLogicalName}.{fieldName} on id {entityId}.");
            }
            catch (Exception ex)
            {
                logger?.Trace($"UpdateField failed for {entityLogicalName}.{fieldName} on id {entityId}: {ex}");
                throw;
            }
        }
    }
}
