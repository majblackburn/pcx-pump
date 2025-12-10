using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Custom API plugin responsible for removing an existing product.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The plugin expects a bound <c>boost_product</c> entity reference in the <c>Target</c> parameter
	/// and writes operation results to the following output parameters:
	/// </para>
	/// <list type="bullet">
	///   <item><c>success</c> (Boolean): Indicates whether the product was successfully removed.</item>
	///   <item><c>message</c> (String): Contains a descriptive message about the operation result.</item>
	/// </list>
	/// </remarks>
	public class RemoveProduct : ProductPluginBase
	{
		public RemoveProduct(string jsonConfig = null)
			: base(jsonConfig) { }

		/// <summary>
		/// Executes the removal of a product.
		/// </summary>
		public override void Execute(IServiceProvider serviceProvider)
		{
			bool success = false;
			string message = string.Empty;

			try
			{
				base.Execute(serviceProvider);

				TracingService.Trace("[RemoveProduct] ProductId={0}, ProductName={1}", ProductId, ProductName);

				success = SubscriptionService.RemoveProduct(ProductId);

				message = success
					? $"Product '{ProductId}' was successfully removed."
					: $"No product found.";
			}
			catch (Exception ex)
			{
				message = $"Error removing product: {ex.Message}";
				TracingService.Trace("[RemoveProduct] Exception: {0}", ex);
			}
			finally
			{
				Context.OutputParameters["success"] = success;
				Context.OutputParameters["message"] = message;
				TracingService.Trace("[RemoveProduct] Completed: success={0}, message={1}", success, message);
			}
		}
	}
}
