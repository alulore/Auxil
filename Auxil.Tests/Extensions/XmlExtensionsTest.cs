using System.Xml;
using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(XmlExtensions))]
public sealed class XmlExtensionsTest
{
	[Fact]
	public void GetAttributeValue()
	{
		XmlElement element = CreateElement();

		element.GetAttributeValue("name").ShouldBe("value");

		XmlElement element2 = CreateElement();

		element2.GetAttributeValue("missing").ShouldBeNull();

		XmlDocument document = new();
		XmlElement element3 = document.CreateElement("root");

		element3.GetAttributeValue("anything").ShouldBeNull();
	}

	private static XmlElement CreateElement()
	{
		XmlDocument document = new();
		XmlElement element = document.CreateElement("root");
		element.SetAttribute("name", "value");

		return element;
	}
}
