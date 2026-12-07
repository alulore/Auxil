using System.Xml;

namespace Auxil.Extensions;

/// <summary>Provides convenience members for working with XML elements.</summary>
[PublicAPI]
public static class XmlExtensions
{
	/// <param name="element">The element to inspect.</param>
	extension(XmlElement element)
	{
		/// <summary>Returns the value of the named attribute, or <c>null</c> when it is missing.</summary>
		/// <param name="attribute">The attribute name.</param>
		public string? GetAttributeValue(string attribute) =>
			element.Attributes.GetNamedItem(attribute)?.Value;
	}
}
