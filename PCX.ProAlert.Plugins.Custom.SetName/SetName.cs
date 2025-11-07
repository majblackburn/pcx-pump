using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using PCX.ProAlert.Common;
using System;
using System.Linq;
using System.Collections.Generic;
using DHS.BOOST.SetName;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace PCX.ProAlert.Plugins.Custom.SetName
{
    public class SetName : PluginBase
    {
        private readonly string _unsecureString;
        private const string publisher = "boost";

        public SetName(string unsecureString)
        {
            if (string.IsNullOrWhiteSpace(unsecureString))
            {
                throw new InvalidPluginExecutionException("UnSecure strings providing a format are required for this plugin to execute");
            }
            _unsecureString = unsecureString;
        }

        private static string GetEntityPrimaryName(IOrganizationService service, string primaryEntityName)
        {
            RetrieveEntityRequest retrieveEntityRequest = new RetrieveEntityRequest
            {
                EntityFilters = EntityFilters.Entity,
                LogicalName = primaryEntityName
            };
            RetrieveEntityResponse entityResponse = (RetrieveEntityResponse)service.Execute(retrieveEntityRequest);
            EntityMetadata entityMetaData = entityResponse?.EntityMetadata;
            return entityMetaData?.PrimaryNameAttribute;
        }

        public override void Execute(IServiceProvider serviceProvider)
        {
            base.Execute(serviceProvider);
            logger.Trace("Beginning of SetPrimaryName Execute v2");

            string concatenatedName = null;
            string primaryEntityNameAttribute = null;
            Entity entity = null;
            if (!(context.InputParameters["Target"] is Entity entityAssubmitted))
            {
                logger.Trace($"Aborting: Target is not of type Entity.");
                return;
            }
            else entity = entityAssubmitted;

            if (context.Stage < 30)
            {
                if (context.PreEntityImages?.Contains("Image") ?? false)
                {
                    logger.Trace("Getting PreImage");
                    var pre = context.PreEntityImages["Image"];
                    foreach (var attr in pre.Attributes)
                    {
                        if (!entity.Attributes.Contains(attr.Key))
                        {
                            entity.Attributes.Add(attr.Key, attr.Value);
                        }
                    }
                }
            }
            else if (context.PostEntityImages?.Contains("Image") ?? false)
            {
                logger.Trace("Getting PostImage");
                entity = context.PostEntityImages["Image"];
            }

            ConfigFormat config = null;
            if (_unsecureString.Contains("{") && _unsecureString.Contains("}"))
            {  // crude check for json format
                config = new JavaScriptSerializer().Deserialize<ConfigFormat>(_unsecureString);
            }

            // simple logic - comma delimited fields to concatenate
            if (config == null || string.IsNullOrEmpty(config.Format))
            {
                bool flowControl = TryConcatenateNameFields(ref concatenatedName, entity);
                if (!flowControl)
                {
                    logger.Trace("Ending plugin, TryConcatenate returned false");
                    return;
                }
            }
            else if (config != null)
            {
                var format = config.Format;

                var tokenRegex = new Regex(@"\{(?<key>[^\{\}]+)\}", RegexOptions.Compiled); //new Regex(@"{.*?)\}");
                var keys = tokenRegex.Matches(format);//.Select(m => m.Groups["key"].Value).Distinct();

                logger.Trace("iterating through keys");
                var missingKeys = new List<string>();
                foreach (Match match in keys)
                {
                    logger.Trace($"key: {match.Groups["key"].Value}");
                    var key = match.Groups["key"].Value;
                    var attrType = AttributeHelperClass.GetAttributeType(logger, entity, key);
                    if (!string.IsNullOrEmpty(attrType))
                    {
                        logger.Trace($"Attribute {key} found on entity {entity.LogicalName} with type {attrType}");
                        string attrVal = AttributeHelperClass.GetAttributeValueBasedOnType(serviceSystemAccount, service, logger, entity, entity, attrType, key, true);

                        // if entityreference name is empty, try to get the name. For some creation case, lookup id is available but name is not available yet
                        if (attrType.ToLower().Equals("entityreference") && string.IsNullOrEmpty(attrVal))
                        {
                            attrVal = AttributeHelperClass.GetEntityReferenceName(service, publisher, entity.GetAttributeValue<EntityReference>(key), logger);
                        }
                        if (string.IsNullOrEmpty(attrVal) && config.RequireAll)
                        {
                            logger.Trace($"Value for {key} is null or empty");
                            missingKeys.Add(key);
                        }
                        format = format.Replace(match.Value, attrVal);
                        logger.Trace($"Replaced {match.Value} with {attrVal}, current string: {format}");
                    }
                    else if (config.RequireAll)
                    {
                        logger.Trace($"Attribute {key} not found on entity {entity.LogicalName}");
                        missingKeys.Add(key);
                    }
                    else
                    {
                        format = format.Replace(match.Value, string.Empty);
                        logger.Trace($"Attribute {key} not found on entity {entity.LogicalName}, replacing with empty string, current string: {format}");
                    }
                }
                if (missingKeys.Any())
                {
                    logger.Trace("missing keys detected, not updating");
                    return;
                }
                else
                    concatenatedName = format;

                if (!string.IsNullOrWhiteSpace(config?.TargetFieldName))
                {
                    primaryEntityNameAttribute = config.TargetFieldName;
                }
            }
            if (!String.IsNullOrWhiteSpace(concatenatedName))
            {
                logger.Trace($"name to update: {concatenatedName}");
                if (string.IsNullOrWhiteSpace(primaryEntityNameAttribute)) // if not presented in config, get the primary name attribute of the entity
                {
                    logger.Trace("Getting primary name attribute from entity metadata (use 'TargetFieldName' in config json to avoid this");
                    primaryEntityNameAttribute = GetEntityPrimaryName(service, context.PrimaryEntityName);
                }

                if (entityAssubmitted.Contains(primaryEntityNameAttribute)
                    && !(config?.OverrideIfSet ?? false))// not overriding existing name unless specified in config
                {
                    logger.Trace($"We are setting the field {primaryEntityNameAttribute}, so we will not calculate it");
                    return;
                }
                if (context.Stage > 30 || context.Mode == 1)// postoperation or asynchronous
                {
                    logger.Trace($"Getting updated entity name {concatenatedName}");
                    Entity updatedEntity = new Entity(context.PrimaryEntityName)
                    {
                        Id = entity.Id
                    };
                    updatedEntity[primaryEntityNameAttribute] = concatenatedName;
                    service.Update(updatedEntity);
                }
                else // preoperation, do not add new update call
                {
                    logger.Trace($"Setting entity name in preoperation {concatenatedName}");
                    entity[primaryEntityNameAttribute] = concatenatedName;
                }
                logger.Trace("Ending of SetPrimaryName Execute");
            }
        }

        private bool TryConcatenateNameFields(ref string concatenatedName, Entity entity)
        {
            List<string> nameValuesToBeConcatinated = new List<string>();
            string[] concatenationFields = _unsecureString.Split(',');
            bool noSpace = false;

            logger.Trace("Starting Concatenation");

            foreach (string fieldName in concatenationFields)
            {
                string trimmedFieldName = fieldName.Trim();
                if (trimmedFieldName.ToLower() == "nospace")
                {
                    noSpace = true;
                    continue;
                }

                string attrType = AttributeHelperClass.GetAttributeType(logger, entity, trimmedFieldName);
                logger.Trace($"{trimmedFieldName} {attrType}");
                if (!string.IsNullOrEmpty(attrType))
                {
                    string attrVal;
                    if (attrType.ToLower().Equals("entityreference") && context.MessageName.ToLower().Equals("create"))
                    {
                        object retrievedFieldValue = entity.GetAttributeValue<object>(trimmedFieldName);
                        EntityReference lookupFieldValue = (EntityReference)retrievedFieldValue;
                        string primaryEntityAttributeName = GetEntityPrimaryName(service, lookupFieldValue.LogicalName);
                        Entity lookupEntity = service.Retrieve(lookupFieldValue.LogicalName, lookupFieldValue.Id, new ColumnSet(primaryEntityAttributeName));
                        attrVal = entity.Contains(trimmedFieldName) ? lookupEntity.GetAttributeValue<string>(primaryEntityAttributeName) : string.Empty;
                        logger.Trace($"attrVal {attrVal}");
                    }
                    else
                    {
                        attrVal = AttributeHelperClass.GetAttributeValueBasedOnType(serviceSystemAccount, service, logger, entity, null, attrType, trimmedFieldName, true);
                        logger.Trace($"attrVal {attrVal}");
                    }

                    nameValuesToBeConcatinated.Add(attrVal);
                }
            }

            string separator = noSpace ? "-" : " - ";

            concatenatedName = string.Join(separator, nameValuesToBeConcatinated);

            logger.Trace("Ending of TryConcatenate");
            return true;
        }
    }
}
