using Microsoft.Xrm.Sdk;
using System;

namespace PCX.ProAlert.Common
{
    public abstract class PluginBase : IPlugin
    {
        protected IPluginExecutionContext context;
        protected IOrganizationService service;
        protected IOrganizationService serviceSystemAccount;
        protected ITracingService logger;
        public virtual void Execute(IServiceProvider serviceProvider)
        {
            logger = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));
            IOrganizationServiceFactory serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            service = serviceFactory.CreateOrganizationService(context.UserId);
            serviceSystemAccount = serviceFactory.CreateOrganizationService(null);
        }

        public Entity GetEntity(IPluginExecutionContext context)
        {
            Entity entity = null;
            if (context.InputParameters.Contains("Target") && context.InputParameters["Target"] is Entity entity1)
            {
                entity = entity1;
            }
            return entity;
        }

        public Entity GetPreImage(IPluginExecutionContext context)
        {
            Entity preImage = null;
            if (context.PreEntityImages.Contains("Image"))
            {
                preImage = context.PreEntityImages["Image"];
            }
            return preImage;
        }

        public Entity GetPostImage(IPluginExecutionContext context)
        {
            Entity postImage = null;
            if (context.PostEntityImages.Contains("Image"))
            {
                postImage = context.PostEntityImages["Image"];
            }
            return postImage;
        }

        public bool TryGetPreAndPostEntityImages(IPluginExecutionContext context, out Entity preImage, out Entity postImage)
        {
            //Confirm PreImage existence.
            if (!context.PreEntityImages.Contains("Image"))
            {
                throw new InvalidPluginExecutionException($"Exception: Pre Entity Image not provided. Please check plugin registration information.");
            }

            //Confirm PostImage existence.
            if (!context.PostEntityImages.Contains("Image"))
            {
                throw new InvalidPluginExecutionException($"Exception: Post Entity Image not provided. Please check plugin registration information.");
            }

            //Set our images to their corresponding output variables and return success.
            preImage = context.PreEntityImages["Image"];
            postImage = context.PostEntityImages["Image"];
            return true;
        }
    }
}
