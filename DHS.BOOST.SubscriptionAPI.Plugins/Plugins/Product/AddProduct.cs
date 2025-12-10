using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Custom API plugin for adding a new product.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The plugin expects a bound <c>boost_product</c> entity reference in the <c>Target</c> parameter
	/// and writes operation results to the following output parameters:
	/// </para>
	/// <list type="bullet">
	///   <item><c>success</c> (Boolean): Indicates whether the provider operation succeeded.</item>
	///   <item><c>message</c> (String): Contains a descriptive message about the operation result.</item>
	/// </list>
	/// </remarks>
	public class AddProduct : ProductPluginBase
	{
		public AddProduct(string jsonConfig = null)
			: base(jsonConfig) { }

		/// <summary>
		/// Executes the "Add Product" custom action for the configured provider.
		/// </summary>
		public override void Execute(IServiceProvider serviceProvider)
		{
			bool success = false;
			string message = string.Empty;

			try
			{
				base.Execute(serviceProvider);

				TracingService.Trace("[AddProduct] ProductId={0}, ProductName={1}", ProductId, ProductName);

				success = SubscriptionService.AddProduct(ProductId);

				message = success
					? $"Product '{ProductId}' was successfully added."
					: $"Provider failed to add product '{ProductId}'.";
			}
			catch (Exception ex)
			{
				message = $"Error adding product: {ex.Message}";
				TracingService.Trace("[AddProduct] Exception: {0}", ex);
			}
			finally
			{
				Context.OutputParameters["success"] = success;
				Context.OutputParameters["message"] = message;
				TracingService.Trace("[AddProduct] Completed: success={0}, message={1}", success, message);
			}
		}
	}
}