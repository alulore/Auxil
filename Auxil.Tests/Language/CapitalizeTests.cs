using System.Globalization;
using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Capitalizing the first grapheme.</summary>
public sealed class CapitalizeTests
{
	[Theory]
	[InlineData("en", "hello world", "Hello world")]
	[InlineData("en", "Hello", "Hello")]
	[InlineData("en", "hELLO", "HELLO")]
	[InlineData("en", "", "")]
	[InlineData("en", "1st", "1st")]
	[InlineData("fr", "éclair", "Éclair")]
	[InlineData("de", "über", "Über")]
	[InlineData("ru", "привет мир", "Привет мир")]
	[InlineData("el", "ωραία", "Ωραία")]
	[InlineData("ja", "こんにちは", "こんにちは")]
	[InlineData("en", "éx", "Éx")]
	public void Capitalize_UppercasesTheFirstGrapheme(string code, string text, string expected) =>
		Languages.Get(code).Capitalize(text).ShouldBe(expected);

	[Fact]
	public void Capitalize_ReturnsTheSameStringWhenNothingChanges()
	{
		string text = "Already";

		Languages.English.Capitalize(text).ShouldBeSameAs(text);
	}

	[Fact]
	public void Capitalize_IgnoresTheCurrentCulture() =>
		CultureScope
			.Run("tr-TR", () => Languages.English.Capitalize("istanbul"))
			.ShouldBe("Istanbul");

	[Fact]
	public void Culture_IsNotTheCurrentCulture() =>
		CultureScope
			.Run("tr-TR", () => Languages.English.Culture.Name)
			.ShouldBe(CultureInfo.GetCultureInfo("en").Name);
}
