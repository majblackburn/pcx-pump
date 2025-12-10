using System.Xml.Serialization;

namespace DHS.BOOST.SubscriptionAPI.Granicus
{
	/// <summary>
	/// Represents a Granicus subscriber entity.
	/// </summary>
	/// <remarks>
	/// This class maps to the XML structure expected by the Granicus API when creating or updating a subscriber.
	/// </remarks>
	/// <example>
	/// For an example request payload, see <c>GranicusSubscriber.xml</c>.
	/// </example>
	[XmlRoot("subscriber")]
	public class GranicusSubscriber
	{
		[XmlElement("id")]
		public int Id { get; set; }

		[XmlElement("email")]
		public string Email { get; set; }

		[XmlElement("phone")]
		public string Phone { get; set; }

		[XmlElement("country-code")]
		public string CountryCode { get; set; }

		[XmlElement("send-notifications")]
		public bool SendNotifications { get; set; }

		[XmlElement("digest-for")]
		public int DigestFor { get; set; }

		[XmlElement("link")]
		public string Link { get; set; }
	}
}

