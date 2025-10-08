using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PCX.ProAlert.Common
{

    public class PluginHelper
    {

        /* Reference Links:
         * https://docs.microsoft.com/en-us/dynamics365/customer-engagement/developer/entities/sdkmessageprocessingstep
         * https://docs.microsoft.com/en-us/dynamics365/customer-engagement/developer/entities/sdkmessageprocessingstepimage
         * https://docs.microsoft.com/en-us/dynamics365/customer-engagement/developer/entities/sdkmessage
         * https://docs.microsoft.com/en-us/dynamics365/customer-engagement/developer/entities/sdkmessagefilter
         */
        #region properties
        // these are some of the properties needed to set up steps, since some are pretty much rarely going to change we can set them up and let
        // them be changed if needed
        // set this in the constructor
        private IOrganizationService OrgService { get; set; }
        #endregion

        #region Constructor
        public PluginHelper(IOrganizationService service)
        {
            OrgService = service;
        }
        #endregion

        public EntityReference CreatePluginStep(string assemblyName, string pluginName, string messageName, string primaryEntity, bool runAsAdmin, CrmPluginStepStage stage = CrmPluginStepStage.PostOperation,
            CrmPluginStepMode executionMode = CrmPluginStepMode.Asynchronous, int executionOrder = 10, CrmPluginStepDeployment deployment = CrmPluginStepDeployment.ServerOnly, string filterList = null)
        {
            // for this we need to do several things.  
            // get the plugin assembly Id
            // get the plugin id
            // get the message id's for the desired message name
            // get the message filter id for the primary entity and messsage - it's the validation that the desired message can be added to the primary entity
            // 
            // once the items are retrieved we want to verify that the plugin step doesn't already exist
            // 
            EntityReference assemblyReference = GetPluginAssembly(assemblyName);
            EntityReference pluginReference = GetPlugin(assemblyReference, pluginName);
            EntityReference messageReference = GetMessages(messageName);
            EntityReference messageFilterRefernece = GetMessageFilter(primaryEntity, messageReference);

            // if we don't have the message already then we have to create it
            if (!DoesMessageExist(messageReference, messageFilterRefernece, pluginReference))
            {
                string text = $"{pluginName}: {messageName} of {primaryEntity}";

                Entity sdkMessageProcessingStep = new Entity("sdkmessageprocessingstep"); // Logical name "sdkmessageprocessingstep", Typecode 4608
                sdkMessageProcessingStep["name"] = sdkMessageProcessingStep.Attributes["description"] = text;  // attribute name is "name"
                // mode is synch or async
                sdkMessageProcessingStep["mode"] = new OptionSetValue((int)executionMode);
                // processing order 
                sdkMessageProcessingStep["rank"] = executionOrder;
                // 10 pre-validation
                // 20 pre-operation
                // 40 post-operation
                // 50 is depreciated (uses mode to specify async) - not included in enum
                sdkMessageProcessingStep["stage"] = new OptionSetValue((int)stage);
                // this is for offline, 0 server, 1 offline, 2 both
                sdkMessageProcessingStep["supporteddeployment"] = new OptionSetValue((int)deployment);
                // this is 0 parent or 1 for child - says obsolete, but not sure what it's for
                sdkMessageProcessingStep["invocationsource"] = new OptionSetValue(1);
                // this is system required, so not sure why it is listed as oblsolete, since it is the plugin that the step is for
                sdkMessageProcessingStep["plugintypeid"] = pluginReference; // entity Reference "plugintypeid"
                sdkMessageProcessingStep["sdkmessageid"] = messageReference; //entity Reference "sdkmessageid"
                sdkMessageProcessingStep["sdkmessagefilterid"] = messageFilterRefernece; // entity Reference "sdkmessagefilterid"

                // if the plugin should be run as the system account then look it up and set it
                if (runAsAdmin)
                {
                    EntityReference systemUser = GetSystemUser();
                    if (systemUser != null)
                    {
                        sdkMessageProcessingStep["impersonatinguserid"] = systemUser; // entity refference "impersonatinguserid"
                    }
                }

                if (!string.IsNullOrEmpty(filterList))
                {
                    sdkMessageProcessingStep["filteringattributes"] = filterList; // string "filteringattributes"
                }
                Guid guid = OrgService.Create(sdkMessageProcessingStep.ToEntity<Entity>());
                return new EntityReference("sdkmessageprocessingstep", guid);
            }

            // if we didn't create one return null
            return null;
        }

        public void CreateImage(EntityReference stepRefference, string imageName, string attributeList, PluginImageType imageType)
        {
            Entity sdkMessageProcessingStepImage = new Entity("sdkmessageprocessingstepimage"); // "sdkmessageprocessingstepimage"  EntityTypeCode = 4615
            sdkMessageProcessingStepImage["name"] = imageName;
            sdkMessageProcessingStepImage["entityalias"] = imageName; // string "entityalias"
            sdkMessageProcessingStepImage["sdkmessageprocessingstepid"] = stepRefference; // Enity Reference field name "sdkmessageprocessingstepid"
            sdkMessageProcessingStepImage["imagetype"] = new OptionSetValue((int)imageType); // "imagetype"
            // this seems to be Target in most of the existing images, not clear why it should be different
            sdkMessageProcessingStepImage["messagepropertyname"] = "Target"; // string "messagepropertyname"

            // the attributes1 is a list of fields to be passed for the image
            if (!string.IsNullOrEmpty(attributeList))
            {
                sdkMessageProcessingStepImage["attributes"] = attributeList; // string "attributes"
            }

            Entity image = sdkMessageProcessingStepImage.ToEntity<Entity>();
            Guid imageId = OrgService.Create(image);

        }

        public Entity GetStepImage(EntityReference sdkMessageProcessingStep)
        {
            QueryExpression sdkMessageQuery = new QueryExpression("sdkmessageprocessingstepimage")
            {
                ColumnSet = new ColumnSet("sdkmessageprocessingstepid", "name")
            };
            sdkMessageQuery.Criteria.AddCondition("sdkmessageprocessingstepid", ConditionOperator.Equal, sdkMessageProcessingStep.Id);

            EntityCollection messages = OrgService.RetrieveMultiple(sdkMessageQuery);
            if (messages.Entities.Count == 0)
            {
                throw new Exception($"SDK Image was not found.");
            }
            return messages.Entities[0];

        }
        public EntityCollection GetStepImages(EntityReference sdkMessageProcessingStep)
        {
            QueryExpression sdkMessageQuery = new QueryExpression("sdkmessageprocessingstepimage")
            {
                ColumnSet = new ColumnSet("sdkmessageprocessingstepid", "name")
            };
            sdkMessageQuery.Criteria.AddCondition("sdkmessageprocessingstepid", ConditionOperator.Equal, sdkMessageProcessingStep.Id);

            EntityCollection messages = OrgService.RetrieveMultiple(sdkMessageQuery);
            if (messages.Entities.Count == 0)
            {
                throw new Exception($"SDK Image was not found.");
            }
            return messages;

        }
        /// <summary>
        /// Gets a entity reference to the plugin assembly if it is found
        /// </summary>
        /// <param name="assemblyName">The name of the assembly to find.  This should be the full assembly name.</param>
        /// <returns></returns>
        public EntityReference GetPluginAssembly(string assemblyName)
        {
            // first query for the specific plugin by the name passed
            QueryExpression pluginAssemblyQuery = new QueryExpression("pluginassembly")
            {
                ColumnSet = new ColumnSet("pluginassemblyid", "name")
            };
            pluginAssemblyQuery.Criteria.AddCondition("name", ConditionOperator.Equal, assemblyName);
            EntityCollection results = OrgService.RetrieveMultiple(pluginAssemblyQuery);

            // if we have a match return it
            if (results.Entities.Count == 1)
            {
                return results.Entities[0].ToEntityReference();
            }
            // if nothing was returned do a query for all visible assemblies and see if maybe it's a case issue
            else if (results.Entities.Count == 0)
            {
                QueryExpression fullAssemblyQuery = new QueryExpression("pluginassembly")
                {
                    ColumnSet = new ColumnSet("pluginassemblyid", "name")
                };
                fullAssemblyQuery.Criteria.AddCondition("ishidden", ConditionOperator.Equal, false);
                EntityCollection fullResults = OrgService.RetrieveMultiple(fullAssemblyQuery);
                foreach (Entity assembly in fullResults.Entities)
                {
                    if (assembly["name"].ToString().ToLower() == assemblyName.ToLower())
                    {
                        return assembly.ToEntityReference();
                    }
                }

                // if we didn't have a matchin the direct query or the matching, toss an error
                throw new Exception($"Assembly {assemblyName} not found");

            }
            // this should never be reached, but .net wants it to compile happily
            return null;
        }

        /// <summary>
        /// Gets the reference to the plugin
        /// </summary>
        /// <param name="assembly">The assembly refrence the plugin is in</param>
        /// <param name="pluginName">The name of the plugin</param>
        /// <returns></returns>
        public EntityReference GetPlugin(EntityReference assembly, string pluginName)
        {
            QueryExpression pluginQuery = new QueryExpression("plugintype")
            {
                ColumnSet = new ColumnSet("plugintypeid", "name")
            };
            // the id pluginQuery the plugin assembly
            pluginQuery.Criteria.AddCondition("pluginassemblyid", ConditionOperator.Equal, assembly.Id);
            // this looks to be the plugin name
            pluginQuery.Criteria.AddCondition("typename", ConditionOperator.Equal, pluginName);

            EntityCollection plugins = OrgService.RetrieveMultiple(pluginQuery);
            // if we have a match return it
            if (plugins.Entities.Count == 1)
            {
                return plugins.Entities[0].ToEntityReference();
            }
            else if (plugins.Entities.Count == 0)
            {
                // if there is no match get all teh plugins for the assembly and try a case insensitive match
                QueryExpression fullAssemblyQuery = new QueryExpression("pluginassembly")
                {
                    ColumnSet = new ColumnSet("pluginassemblyid", "name")
                };
                fullAssemblyQuery.Criteria.AddCondition("pluginassemblyid", ConditionOperator.Equal, assembly.Id);
                EntityCollection fullResults = OrgService.RetrieveMultiple(fullAssemblyQuery);
                foreach (Entity plugin in fullResults.Entities)
                {
                    if (plugin["name"].ToString().ToLower() == pluginName.ToLower())
                    {
                        return plugin.ToEntityReference();
                    }
                }

                throw new Exception($"Plugin Type {pluginName} was not found in Assembly {assembly.Name}");
            }

            return null;
        }

        public EntityReference GetMessages(string messageName)
        {
            QueryExpression sdkMessageQuery = new QueryExpression("sdkmessage")
            {
                ColumnSet = new ColumnSet("sdkmessageid", "name")
            };
            sdkMessageQuery.Criteria.AddCondition("name", ConditionOperator.Equal, messageName);

            EntityCollection messages = OrgService.RetrieveMultiple(sdkMessageQuery);
            if (messages.Entities.Count == 0)
            {
                throw new Exception($"SDK MessageName {messageName} was not found.");
            }
            return messages.Entities[0].ToEntityReference();

        }

        public EntityReference GetMessageFilter(string primaryEntity, EntityReference message)
        {

            QueryExpression sdkMessageFilterQuery = new QueryExpression("sdkmessagefilter")
            {
                ColumnSet = new ColumnSet("sdkmessagefilterid")
            };
            sdkMessageFilterQuery.Criteria.AddCondition("primaryobjecttypecode", ConditionOperator.Equal, primaryEntity);
            sdkMessageFilterQuery.Criteria.AddCondition("sdkmessageid", ConditionOperator.Equal, message.Id);

            EntityCollection messgaeFilters = OrgService.RetrieveMultiple(sdkMessageFilterQuery);
            if (messgaeFilters.Entities.Count == 0)
            {
                throw new Exception($"SDK Message Filter for {primaryEntity} message {message.Name} was not found.");
            }
            return messgaeFilters.Entities[0].ToEntityReference();

        }

        //public bool DoesMessageExist(string assemblyName, string pluginName, SdkMessageName messageName, string targetEntity)
        //{

        //}

        public bool DoesMessageExist(EntityReference messageReference, EntityReference messageFilterReference, EntityReference pluginTypeReference)
        {
            bool result = false;

            QueryExpression messageQuery = new QueryExpression
            {
                EntityName = "sdkmessageprocessingstep",
                ColumnSet = new ColumnSet("sdkmessageprocessingstepid")
            };
            messageQuery.Criteria.AddCondition("sdkmessageid", ConditionOperator.Equal, messageReference.Id);
            messageQuery.Criteria.AddCondition("sdkmessagefilterid", ConditionOperator.Equal, messageFilterReference.Id);
            messageQuery.Criteria.AddCondition("plugintypeid", ConditionOperator.Equal, pluginTypeReference.Id);

            EntityCollection results = OrgService.RetrieveMultiple(messageQuery);
            if (results.Entities.Count > 0)
            {
                result = true;
            }

            return result;
        }

        public Entity GetExistingProcessingStep(EntityReference messageReference, EntityReference messageFilterReference, EntityReference pluginTypeReference)
        {
            QueryExpression messageQuery = new QueryExpression
            {
                EntityName = "sdkmessageprocessingstep",
                ColumnSet = new ColumnSet("sdkmessageprocessingstepid", "filteringattributes")
            };
            messageQuery.Criteria.AddCondition("sdkmessageid", ConditionOperator.Equal, messageReference.Id);
            messageQuery.Criteria.AddCondition("sdkmessagefilterid", ConditionOperator.Equal, messageFilterReference.Id);
            messageQuery.Criteria.AddCondition("plugintypeid", ConditionOperator.Equal, pluginTypeReference.Id);

            EntityCollection results = OrgService.RetrieveMultiple(messageQuery);
            if (results.Entities.Count > 0)
            {
                return results.Entities[0];
            }
            else
            {
                return null;
            }
        }

        public void DisableStep(EntityReference stepRefference)
        {
            Entity step = new Entity("sdkmessageprocessingstep")
            {
                Id = stepRefference.Id
            }; // Logical Name "sdkmessageprocessingstep" EntityTypeCode = 4608
            step["statecode"] = new OptionSetValue(1);
            step["statuscode"] = new OptionSetValue(2);

            OrgService.Update(step);
        }

        public void EnableStep(EntityReference stepRefference)
        {
            Entity step = new Entity("sdkmessageprocessingstep")
            {
                Id = stepRefference.Id
            }; // Logical Name "sdkmessageprocessingstep" EntityTypeCode = 4608
            step["statecode"] = new OptionSetValue(0);
            step["statuscode"] = new OptionSetValue(1);

            OrgService.Update(step);
        }

        public EntityReference GetSystemUser()
        {
            QueryByAttribute userQuery = new QueryByAttribute
            {
                EntityName = "systemuser",
                ColumnSet = new ColumnSet("lastname"),
                Attributes = { "lastname", "isdisabled" },
                Values = { "SYSTEM", true }
            };

            EntityCollection users = OrgService.RetrieveMultiple(userQuery);

            if (users.Entities.Count == 1)
            {
                return users.Entities[0].ToEntityReference();
            }
            else
            {
                return null;
            }
        }


        public void DeleteStep(IOrganizationService orgService, ITracingService tracingService, string strEntityName, string stepName, Guid PluginStepId, Guid PluginTypeId)
        {
            try
            {
                tracingService.Trace($"Deleting step: {stepName} for entity {strEntityName}");
                Guid sdkMessageId = GetSdkMessageId(orgService, tracingService, stepName);
                Guid sdkMessageFilterId = GetSdkMessageFilterId(orgService, tracingService, strEntityName, stepName, sdkMessageId);
                Entity pluginStep = GetPluginStep(orgService, tracingService, sdkMessageId, sdkMessageFilterId, PluginTypeId);
                if (pluginStep == null)
                {
                    tracingService.Trace($"Step not found to delete. Skipping {stepName} on {strEntityName}.");
                    return;
                }
                orgService.Delete("sdkmessageprocessingstep", PluginStepId);
                tracingService.Trace("Step deleted successfully");
                return;
            }
            catch (Exception ex)
            {
                tracingService.Trace($"Error deleting step : {ex.Message}");
                throw;
            }
        }

        public Guid GetPluginTypeId(IOrganizationService orgService, string AssemblyName, string PluginTypeName)
        {
            Guid id;
            try
            {
                QueryExpression query = new QueryExpression("pluginassembly")
                {
                    ColumnSet = new ColumnSet("pluginassemblyid")
                };
                query.Criteria.AddCondition(new ConditionExpression("name", ConditionOperator.Equal, AssemblyName));
                IEnumerable<Entity> entities = orgService.RetrieveMultiple(query).Entities;

                if (entities.Count() == 0)
                {
                    throw new Exception(string.Format("Assembly {0} not found", AssemblyName));
                }
                Guid guid = entities.FirstOrDefault().Id;

                query = new QueryExpression("plugintype")
                {
                    ColumnSet = new ColumnSet("plugintypeid")
                };
                query.Criteria.AddCondition(new ConditionExpression("pluginassemblyid", ConditionOperator.Equal, guid));
                query.Criteria.AddCondition(new ConditionExpression("typename", ConditionOperator.Equal, PluginTypeName));
                IEnumerable<Entity> entities1 = orgService.RetrieveMultiple(query).Entities;

                if (entities1.Count() == 0)
                {
                    throw new Exception(string.Format("Plugin Type {0} was not found in Assembly {1}", PluginTypeName, AssemblyName));
                }
                id = entities1.FirstOrDefault().Id;
            }
            catch (InvalidPluginExecutionException invalidPluginExecutionException)
            {
                throw invalidPluginExecutionException;
            }
            catch (Exception exception)
            {
                throw exception;
            }
            return id;
        }

        public Entity GetPluginStep(IOrganizationService service, ITracingService tracingService, Guid sdkMessageId, Guid sdkMessageFilterId, Guid PluginTypeId)
        {
            try
            {
                tracingService.Trace("Enter: GetPluginStep");
                QueryExpression queryExpression = new QueryExpression("sdkmessageprocessingstep")
                {
                    ColumnSet = new ColumnSet("sdkmessagefilterid", "sdkmessageprocessingstepsecureconfigid", "statecode", "statuscode")
                };
                queryExpression.Criteria.AddCondition("plugintypeid", ConditionOperator.Equal, PluginTypeId);
                queryExpression.Criteria.AddCondition("sdkmessageid", ConditionOperator.Equal, sdkMessageId);
                queryExpression.Criteria.AddCondition("sdkmessagefilterid", ConditionOperator.Equal, sdkMessageFilterId);
                EntityCollection entityCollection = service.RetrieveMultiple(queryExpression);

                if (entityCollection.Entities != null && entityCollection.Entities.Count > 0)
                {
                    return entityCollection.Entities.FirstOrDefault();
                }

                tracingService.Trace($"SDK Step was not found for plugin type {PluginTypeId}.");
                return null;
            }
            catch (Exception ex)
            {
                throw new InvalidPluginExecutionException($"Exception: {ex.Message}");
            }
        }

        public Guid GetSdkMessageFilterId(IOrganizationService orgService, ITracingService tracingService, string EntityLogicalName, string SdkMessageName, Guid SdkMessageId)
        {
            try
            {
                tracingService.Trace("Getting SDK Message Filter Id");
                QueryExpression query = new QueryExpression("sdkmessagefilter")
                {
                    ColumnSet = new ColumnSet("sdkmessagefilterid")
                };
                query.Criteria.AddCondition(new ConditionExpression("primaryobjecttypecode", ConditionOperator.Equal, EntityLogicalName));
                query.Criteria.AddCondition(new ConditionExpression("sdkmessageid", ConditionOperator.Equal, SdkMessageId));
                DataCollection<Entity> entityCollection = orgService.RetrieveMultiple(query).Entities;
                if (entityCollection != null && entityCollection.Count > 0)
                {
                    return entityCollection.FirstOrDefault().Id;
                }

                tracingService.Trace($"SDK message filter was not found for {SdkMessageName}.");
                return Guid.NewGuid();
            }
            catch (Exception ex)
            {
                tracingService.Trace($"Exception: {ex.Message}");
                throw;
            }
        }

        public Guid GetSdkMessageId(IOrganizationService orgService, ITracingService tracingService, string SdkMessageName)
        {
            try
            {
                tracingService.Trace("Getting SDK Message Id");
                QueryExpression query = new QueryExpression("sdkmessage")
                {
                    ColumnSet = new ColumnSet("sdkmessageid")
                };
                query.Criteria.AddCondition(new ConditionExpression("name", ConditionOperator.Equal, SdkMessageName));

                DataCollection<Entity> result = orgService.RetrieveMultiple(query).Entities;
                if (result != null && result.Count > 0)
                {
                    return result.FirstOrDefault().Id;
                }

                throw new InvalidPluginExecutionException($"SDK message Id was not found for {SdkMessageName}.");
            }
            catch (Exception ex)
            {
                tracingService.Trace($"Exception: {ex.Message}");
                throw;
            }
        }
    }
    public enum CrmPluginStepDeployment
    {
        ServerOnly = 0,
        OfflineOnly = 1,
        Both = 2
    }

    public enum CrmPluginStepMode
    {
        Asynchronous = 1,
        Synchronous = 0
    }

    public enum CrmPluginStepStage
    {
        PreValidation = 10,
        PreOperation = 20,
        PostOperation = 40,
    }

    public enum SdkMessageName
    {
        Create,
        Update,
        Delete,
        Retrieve,
        Assign,
        GrantAccess,
        ModifyAccess,
        RetrieveMultiple,
        RetrievePrincipalAccess,
        RetrieveSharedPrincipalsAndAccess,
        RevokeAccess,
        SetState,
        SetStateDynamicEntity,
    }

    public enum PluginImageType
    {
        PreImage = 0,
        PostImage = 1,
        Both = 2
    }

}