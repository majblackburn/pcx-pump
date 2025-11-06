using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DHS.BOOST.SetName
{

    public class DateTimeHelperClass
    {
        public static string GetDateTimeValue(IOrganizationService service, ITracingService logger, string entityName, string fieldName, DateTime retrievedFieldValue)
        {
            if (logger == null) logger = new DummyLogger();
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
        private static string DateFormat(DateTimeAttributeMetadata dateTimeAttributeMetadata, DateTime dateTimeValue, string suffix, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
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
            if (logger == null) logger = new DummyLogger();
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
            if (logger == null) logger = new DummyLogger();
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
            if (logger == null) logger = new DummyLogger();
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
        public static string GetAttributeValueBasedOnType(IOrganizationService serviceSystemAccount, IOrganizationService service, ITracingService logger, Entity entity, Entity postImage, string type, string attributeName, bool returnValueAsText, bool displayInTemplate = false)
        {
            if (logger == null) logger = new DummyLogger();
            string attributeValue = string.Empty;
            logger.Trace($"type : {type}");
            switch (type.ToLower())
            {
                case "string":
                    attributeValue = GetStringFieldValue(attributeName, entity, logger);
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
            if (logger == null) logger = new DummyLogger();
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


        public static bool IsGuid(string inputGuid, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
            bool response = inputGuid != Guid.Empty.ToString() && Guid.TryParse(inputGuid, out _);
            return response;
        }
        public static bool GetTwoOptionsFieldValue(Entity entity, string fieldName, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
            bool response = false;
            if (entity.Attributes.Contains(fieldName)) // && entity.Attributes[fieldName] != null)
            {
                response = entity.GetAttributeValue<bool>(fieldName);
            }

            return response;
        }
        public static string GetStringFieldValue(string fieldName, Entity entity, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
            string response = null;
            if (entity.Attributes.Contains(fieldName)) // && entity.Attributes[fieldName] != null)
            {
                response = entity.GetAttributeValue<string>(fieldName);
            }

            return response;
        }
        public static string GetFieldValueAsString(string attributeName, Entity entity, string fieldType, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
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
        public static EntityReference GetEntityReference(string fieldName, Entity entity, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
            logger.Trace("GetEntityReference");
            EntityReference response = null;
            if (fieldName.Contains("."))
            {
                logger.Trace($"fieldname {fieldName}");
                AliasedValue temp = GetAliasedValue(fieldName, entity);
                logger.Trace($"Aliased Value {temp.Value}");
                return (EntityReference)temp.Value;
            }
            if (entity.Attributes.Contains(fieldName))// && entity.Attributes[fieldName] != null)
            {
                logger.Trace($"entity has {fieldName}");
                response = entity.GetAttributeValue<EntityReference>(fieldName);
            }
            else
                logger.Trace($"entity does not have {fieldName}");

            return response;
        }
        public static AliasedValue GetAliasedValue(string fieldName, Entity entity, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
            logger.Trace("GetAliasedValue");
            AliasedValue response = null;
            if (entity.Attributes.Contains(fieldName))// && entity.Attributes[fieldName] != null)
            {
                response = entity.GetAttributeValue<AliasedValue>(fieldName);
            }

            return response;
        }

        public static Guid GetEntityReferenceId(string fieldName, Entity entity, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
            logger.Trace("GetEntityReferenceId");
            Guid response = Guid.Empty;
            if (entity.Attributes.Contains(fieldName))// && entity.Attributes[fieldName] != null)
            {
                EntityReference entRef = entity.GetAttributeValue<EntityReference>(fieldName);
                if (entRef != null)
                {
                    logger.Trace("enfRef is not null");
                    response = entRef.Id;
                }
            }
            return response;
        }

        public static int GetOptionSetValue(Entity entity, string fieldName, Entity PreImage = null, bool isAlias = false, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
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
        public static string GetMultiselectOptionSetValue(IOrganizationService service, Entity entity, string attributeName, bool returnValueAsText, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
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
            if (logger == null) logger = new DummyLogger();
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
        public static string GetOptionSetTextUsingValue(IOrganizationService service, string entityName, string fieldName, int optionSetValue, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
            // the calling method does not with to retain the metadata, provide a discard variable
            RetrieveAttributeResponse _ = null;
            return GetOptionSetTextUsingValue(service, entityName, fieldName, optionSetValue, ref _);
        }
        public static string GetOptionSetTextUsingValue(IOrganizationService service, string entityName, string fieldName, int optionSetValue, ref RetrieveAttributeResponse attResponse, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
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
            if (logger == null) logger = new DummyLogger();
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

        public static string GetEntityReferenceName(IOrganizationService service, string publisher, EntityReference lookupRef, ITracingService logger = null)
        {
            if (logger == null) logger = new DummyLogger();
            logger.Trace("GetEntityReferenceName");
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
                    refNameField = "name";
                }
                // Retrieve the name
                var entityRef = service.Retrieve(lookupRef.LogicalName, lookupRef.Id, new ColumnSet(refNameField));
                refName = entityRef.GetAttributeValue<string>(refNameField);
                logger.Trace($"Retrieved name: {refName}");
            }
            return refName;
        }
    }
}