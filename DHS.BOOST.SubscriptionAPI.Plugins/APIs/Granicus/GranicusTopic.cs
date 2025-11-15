using System.Collections.Generic;
using System.Xml.Serialization;

namespace DHS.BOOST.SubscriptionAPI.Granicus
{
	/// <summary>
	/// Represents a Granicus topic entity used to define subscription content and configuration settings.
	/// </summary>
	/// <remarks>
	/// This class maps to the XML structure expected by the Granicus API when creating or updating a topic.
	/// </remarks>
	/// <example>
	/// For an example request payload, see <c>GranicusTopic.xml</c>.
	/// </example>
	[XmlRoot("topic")]
	public class GranicusTopic
	{
		[XmlElement("code")]
		public string Code { get; set; }

		[XmlElement("name")]
		public string Name { get; set; }

		[XmlElement("short-name")]
		public string ShortName { get; set; }

		[XmlElement("description")]
		public string Description { get; set; }

		[XmlElement("send-by-email-enabled")]
		public bool SendByEmailEnabled { get; set; }

		[XmlElement("wireless-enabled")]
		public bool WirelessEnabled { get; set; }

		[XmlElement("rss-feed-url")]
		public string RssFeedUrl { get; set; }

		[XmlElement("rss-feed-title")]
		public string RssFeedTitle { get; set; }

		[XmlElement("rss-feed-description")]
		public string RssFeedDescription { get; set; }

		[XmlElement("pagewatch-enabled")]
		public bool PagewatchEnabled { get; set; }

		[XmlElement("pagewatch-suspended")]
		public bool PagewatchSuspended { get; set; }

		[XmlElement("default-pagewatch-results")]
		public int? DefaultPagewatchResults { get; set; }

		[XmlElement("pagewatch-autosend")]
		public bool PagewatchAutosend { get; set; }

		[XmlElement("pagewatch-type")]
		public int PagewatchType { get; set; }

		[XmlElement("watch-tagged-content")]
		public bool WatchTaggedContent { get; set; }

		[XmlArray("pages")]
		[XmlArrayItem("page")]
		public List<GranicusPage> Pages { get; set; }

		[XmlElement("visibility")]
		public string Visibility { get; set; }

		public GranicusTopic()
		{
			Pages = new List<GranicusPage>();
		}
	}

	public class GranicusPage
	{
		[XmlElement("url")]
		public string Url { get; set; }
	}
}

