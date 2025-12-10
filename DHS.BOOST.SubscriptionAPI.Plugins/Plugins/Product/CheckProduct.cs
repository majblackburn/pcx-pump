using System;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	/// <summary>
	/// Custom API plugin responsible for verifying whether a product exists.
	/// </summary>
	/// <remarks>
	/// <para>
	/// The plugin expects a bound <c>boost_product</c> entity reference in the <c>Target</c> parameter
	/// and writes operation results to the following output parameters:
	/// </para>
	/// <list type="bullet">
	///   <item><c>DoesExist</c> (Boolean): Indicates whether the product exists.</item>
	///   <item><c>message</c> (String): Contains a descriptive message about the operation result.</item>
	/// </list>
	/// </remarks>
	public class CheckProduct : ProductPluginBase
	{
		public CheckProduct(string jsonConfig = null)
			: base(jsonConfig) { }

		/// <summary>
		/// Executes the check operation to determine if a product exists.
		/// </summary>
		public override void Execute(IServiceProvider serviceProvider)
		{	
			bool doesExist = false;
			string message = string.Empty;

			try
			{
				base.Execute(serviceProvider);

				TracingService.Trace("[CheckProduct] ProductId={0}, ProductName={1}", ProductId, ProductName);

				doesExist = SubscriptionService.CheckProduct(ProductId);

				message = doesExist
					? $"Product '{ProductId}' exists."
					: $"Product '{ProductId}' does not exist.";
			}
			catch (Exception ex)
			{
				message = $"Error checking product: {ex.Message}";
				TracingService.Trace("[CheckProduct] Exception: {0}", ex);
			}
			finally
			{
				Context.OutputParameters["doesExist"] = doesExist;
				Context.OutputParameters["message"] = message;
				TracingService.Trace("[CheckProduct] Completed: doesExist={0}, message={1}", doesExist, message);
			}
		}
	}
}
