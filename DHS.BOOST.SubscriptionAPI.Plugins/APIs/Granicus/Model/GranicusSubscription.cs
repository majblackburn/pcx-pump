using System.Xml.Serialization;

namespace DHS.BOOST.SubscriptionAPI.Granicus
{
	/// <summary>
	/// Represents a Granicus subscription entity.
	/// </summary>
	/// <remarks>
	/// This class maps to the XML structure expected by the Granicus API when creating or updating a subscription.
	/// </remarks>
	/// <example>
	/// For an example request payload, see <c>GranicusSubscription.xml</c>.
	/// </example>
	[XmlRoot("subscription")]
	public class GranicusSubscription
	{
		[XmlElement("subscriberId")]
		public string SubscriberId { get; set; }

		[XmlElement("topicCode")]
		public string TopicCode { get; set; }
	}
}

