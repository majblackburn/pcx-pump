using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Base for product-related Custom API plugins.
	/// Initializes ProductService and resolves the Product record from Dataverse.
	/// </summary>
	public abstract class ProductPluginBase : CustomApiPluginBase
	{
		protected IProductService ProductService { get; private set; }
		protected string ProductId { get; private set; }
		protected string ProductName { get; private set; }

		protected ProductPluginBase(string jsonConfig = null)
			: base(jsonConfig) { }

		public override void Execute(IServiceProvider serviceProvider)
		{
			base.Execute(serviceProvider);

			// Only create ProductService if it hasn't been injected
			if (ProductService == null)
			{
				var factory = new ProductServiceFactory(Service);
				ProductService = factory.Create(Config)
					?? throw new InvalidPluginExecutionException("Product service provider could not be created.");
			}

			TracingService.Trace($"[ProductPluginBase] Provider: {ProductService.GetType().Name}");

			RetrieveProductRecord(TargetRef);
		}

		/// <summary>
		/// Retrieves the product record.
		/// </summary>
		/// <param name="targetRef"></param>
		/// <exception cref="InvalidPluginExecutionException"></exception>
		private void RetrieveProductRecord(EntityReference targetRef)
		{
			if (targetRef == null)
				throw new InvalidPluginExecutionException("Product Target reference is null.");

			TracingService.Trace("[ProductPluginBase] Retrieving product record...");

			var product = Service.Retrieve(
				targetRef.LogicalName,
				targetRef.Id,
				new ColumnSet("boost_fullname", "boost_abbreviation"));

			if (product == null)
				throw new InvalidPluginExecutionException("Product record not found.");

			ProductId = product.Id.ToString();
			ProductName = product.GetAttributeValue<string>("boost_fullname");

			TracingService.Trace($"[ProductPluginBase] ProductId={ProductId}, Name={ProductName}");
		}

#if DEBUG
		/// <summary>
		/// Test-only setter for injecting a mocked ProductService.
		/// </summary>
		public void SetProductServiceForTest(IProductService mock)
			=> ProductService = mock;
#endif

	}
}
