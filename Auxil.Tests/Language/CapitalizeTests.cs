using System.Globalization;
using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Capitalizing the first grapheme.</summary>
public sealed class CapitalizeTests
{
	[Fact]
	public void Capitalize()
	{
		Cases.Each(
			(string code, string text, string expected) =>
				Languages.Get(code).Capitalize(text).ShouldBe(expected),
			[
				("en", "hello world", "Hello world"),
				("en", "Hello", "Hello"),
				("en", "hELLO", "HELLO"),
				("en", "", ""),
				("en", "1st", "1st"),
				("fr", "éclair", "Éclair"),
				("de", "über", "Über"),
				("ru", "привет мир", "Привет мир"),
				("el", "ωραία", "Ωραία"),
				("ja", "こんにちは", "こんにちは"),
				("en", "éx", "Éx"),
			]
		);

		string text2 = "Already";

		Languages.English.Capitalize(text2).ShouldBeSameAs(text2);

		CultureScope
			.Run("tr-TR", () => Languages.English.Capitalize("istanbul"))
			.ShouldBe("Istanbul");
	}

	[Fact]
	public void Culture_IsNotTheCurrentCulture() =>
		CultureScope
			.Run("tr-TR", () => Languages.English.Culture.Name)
			.ShouldBe(CultureInfo.GetCultureInfo("en").Name);
}
