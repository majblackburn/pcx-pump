using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using System;
using System.Linq;

namespace DHS.BOOST.SubscriptionAPI.Plugins
{
	public static class EnvironmentVariableHelper
	{
		/// <summary>
		/// Retrieves the current value of a Power Platform environment variable.
		/// Falls back to the default value if no runtime value exists.
		/// </summary>
		public static string GetEnvironmentVariableValue(IOrganizationService orgService, string schemaName)
		{
			if (string.IsNullOrWhiteSpace(schemaName))
				throw new ArgumentException("Schema name cannot be null or empty.", nameof(schemaName));

			if (orgService == null)
				throw new ArgumentNullException(nameof(orgService));

			// Query both environmentvariabledefinition and environmentvariablevalue
			var query = new QueryExpression("environmentvariabledefinition")
			{
				ColumnSet = new ColumnSet("defaultvalue"),
				Criteria =
				{
					Conditions =
					{
						new ConditionExpression("schemaname", ConditionOperator.Equal, schemaName)
					}
				},
				TopCount = 1
			};

			// Link to environmentvariablevalue to check for runtime value
			var link = query.AddLink("environmentvariablevalue", "environmentvariabledefinitionid", "environmentvariabledefinitionid", JoinOperator.LeftOuter);
			link.EntityAlias = "value";
			link.Columns = new ColumnSet("value");

			var result = orgService.RetrieveMultiple(query)?.Entities?.FirstOrDefault();
			if (result == null)
				return null;

			// Try runtime value first
			string runtimeValue = result.GetAttributeValue<AliasedValue>("value.value")?.Value as string;
			if (!string.IsNullOrWhiteSpace(runtimeValue))
				return runtimeValue;

			// Fallback to default
			string defaultValue = result.GetAttributeValue<string>("defaultvalue");
			return !string.IsNullOrWhiteSpace(defaultValue) ? defaultValue : null;
		}
	}
}
