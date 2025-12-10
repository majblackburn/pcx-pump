using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace DHS.BOOST.SubscriptionAPI.Granicus
{
	public static class GranicusHelper
	{
		/// <summary>
		/// Serializes an object into an XML string suitable for the Granicus API.
		/// </summary>
		/// <param name="o">The <see cref="object"/> instance to serialize.</param>
		/// <returns>An indented UTF-8 XML string representing the Granicus object.</returns>
		public static string Serialize<T>(object o)
		{
			var serializer = new XmlSerializer(typeof(T));

			var settings = new XmlWriterSettings
			{
				Indent = true,
				Encoding = Encoding.UTF8,
				OmitXmlDeclaration = false
			};

			using (var stringWriter = new StringWriter())
			using (var xmlWriter = XmlWriter.Create(stringWriter, settings))
			{
				serializer.Serialize(xmlWriter, o);
				return stringWriter.ToString();
			}
		}
	}
}