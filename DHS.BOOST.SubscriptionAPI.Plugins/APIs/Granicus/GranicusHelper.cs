using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace DHS.BOOST.SubscriptionAPI.Granicus
{
	public static class GranicusHelper
	{
		public static GranicusTopic CreateGranicusTopic(string topicCode)
		{
			return new GranicusTopic
			{
				Code = topicCode,
				Name = topicCode,
				ShortName = topicCode,
				PagewatchEnabled = false,
				Visibility = "Listed"
			};
		}

		/// <summary>
		/// Serializes a <see cref="GranicusTopic"/> object into an XML string suitable for the Granicus API.
		/// </summary>
		/// <param name="topic">The <see cref="GranicusTopic"/> instance to serialize.</param>
		/// <returns>An indented UTF-8 XML string representing the topic.</returns>
		public static string SerializeTopic(GranicusTopic topic)
		{
			var serializer = new XmlSerializer(typeof(GranicusTopic));

			var settings = new XmlWriterSettings
			{
				Indent = true,
				Encoding = Encoding.UTF8,
				OmitXmlDeclaration = false
			};

			using (var stringWriter = new StringWriter())
			using (var xmlWriter = XmlWriter.Create(stringWriter, settings))
			{
				serializer.Serialize(xmlWriter, topic);
				return stringWriter.ToString();
			}
		}

		///// <summary>
		///// Deserializes an XML string returned by the Granicus API into a <see cref="GranicusTopicResponse"/> object.
		///// </summary>
		///// <param name="xml">The XML string representing the topic response from Granicus.</param>
		///// <returns>A <see cref="GranicusTopicResponse"/> instance containing the topic code and URI.</returns>
		///// <remarks>
		///// Use this method to parse responses from the Granicus API when creating or retrieving topics.
		///// </remarks>
		///// <example>
		///// Example XML response:
		///// <code>
		///// @"<?xml version=""1.0"" encoding=""UTF-8""?>
		///// <topic>
		/////   <to-param>topic123</to-param>
		/////   <topic-uri>/api/account/ACCT001/topics/topic123.xml</topic-uri>
		///// </topic>
		///// </code>
		///// </example>
		//public static GranicusTopicResponse ParseTopicResponse(string xml)
		//{
		//	var serializer = new XmlSerializer(typeof(GranicusTopicResponse));
		//	using (var reader = new StringReader(xml))
		//	{
		//		return (GranicusTopicResponse)serializer.Deserialize(reader);
		//	}
		//}
	}
}