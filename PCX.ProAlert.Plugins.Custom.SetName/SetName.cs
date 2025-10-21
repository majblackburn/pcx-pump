using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Messages;
using Microsoft.Xrm.Sdk.Metadata;
using Microsoft.Xrm.Sdk.Query;
using PCX.ProAlert.Common;
using System;
using System.Linq;
using System.Collections.Generic;
using DHS.BOOST.SetName;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PCX.ProAlert.Plugins.Custom.SetName
{
    public class SetName : PluginBase
    {
        private readonly string _unsecureString;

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
            Entity postImageEntity = null;
            if (!(context.InputParameters["Target"] is Entity entity))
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
            try
            {
                config = JsonSerializer.Deserialize<ConfigFormat>(_unsecureString);
            }
            catch (JsonException ex) { }
            // simple logic - comma delimited fields to concatenate
            if (config == null || string.IsNullOrEmpty(config.Format))
            {
                bool flowControl = TryConcatenateNameFields(ref concatenatedName, entity);
                if (!flowControl)
                {
                    return;
                }
            }
            else if (config != null)
            {
                var format = config.Format;
                
                var tokenRegex = new Regex(@"\{(?<key>[^\{\}]+)\}", RegexOptions.Compiled); //new Regex(@"{.*?)\}");
                var keys = tokenRegex.Matches(format);//.Select(m => m.Groups["key"].Value).Distinct();
            
                var missingKeys = new List<string>();
                foreach (Match match in keys)
                {
                    var key = match.Groups["key"].Value;
                    var attrType = AttributeHelperClass.GetAttributeType(logger, entity, key);
                    if (!string.IsNullOrEmpty(attrType))
                    {
                        string attrVal = AttributeHelperClass.GetAttributeValueBasedOnType(serviceSystemAccount, service, logger, entity, postImageEntity, attrType, key, true);
                        if (string.IsNullOrEmpty(attrVal))
                        {
                            missingKeys.Add(key);
                        }
                        format = format.Replace(match.Value, attrVal);
                    }
                    else
                    {
                        missingKeys.Add(key);
                    }
                }
                if (!missingKeys.Any())
                {
                    concatenatedName = format;
                }
                if (!string.IsNullOrWhiteSpace(config?.TargetFieldName))
                {
                    primaryEntityNameAttribute = config.TargetFieldName;
                }
            }
            if (!String.IsNullOrWhiteSpace(concatenatedName))
            {

                if (string.IsNullOrWhiteSpace(primaryEntityNameAttribute)) // if not presented in config, get the primary name attribute of the entity
                {
                    primaryEntityNameAttribute = GetEntityPrimaryName(service, context.PrimaryEntityName);
                }

                if (entity.Contains(primaryEntityNameAttribute) && !(config?.OverrideIfSet ?? false))// not overriding existing name unless specified in config
                {
                    logger.Trace($"We are setting the field {primaryEntityNameAttribute}, so we will not calculate it");
                    return ;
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
            return true;
        }
    }
}
