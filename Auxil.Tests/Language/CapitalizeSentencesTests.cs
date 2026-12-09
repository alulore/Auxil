using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Capitalizing the first letter of every sentence.</summary>
public sealed class CapitalizeSentencesTests
{
	[Theory]
	[InlineData("\"hi,\" she said. \"yes.\"", "\"Hi,\" she said. \"Yes.\"")]
	[InlineData("'tis fine. it's ok", "'Tis fine. It's ok")]
	[InlineData("Mr. smith is here.", "Mr. smith is here.")]
	[InlineData("hello. how are you? fine!", "Hello. How are you? Fine!")]
	[InlineData("line one\nline two", "Line one\nLine two")]
	[InlineData("line one\r\n\r\nline two", "Line one\r\n\r\nLine two")]
	[InlineData("file.txt is here. check example.com", "File.txt is here. Check example.com")]
	[InlineData("5 apples. 3 pears.", "5 apples. 3 pears.")]
	[InlineData("(see below). yes", "(See below). Yes")]
	[InlineData("see a.com/?q=1 now", "See a.com/?q=1 now")]
	[InlineData("\U0001F600 hello there. ok", "\U0001F600 Hello there. Ok")]
	[InlineData("e.g. this one. and that", "E.g. this one. And that")]
	[InlineData("", "")]
	[InlineData("   ", "   ")]
	[InlineData("  indented. text", "  Indented. Text")]
	[InlineData("wait... what", "Wait... What")]
	[InlineData("pears etc. and more", "Pears etc. and more")]
	[InlineData("at 5 p.m. on friday", "At 5 p.m. on friday")]
	[InlineData("go. now. so did i. then", "Go. Now. So did i. Then")]
	public void CapitalizeSentences_CapitalizesEnglish(string text, string expected) =>
		Languages.English.CapitalizeSentences(text).ShouldBe(expected);

	[Theory]
	[InlineData("fr", "éclair. über", "Éclair. Über")]
	[InlineData("de", "über alles. ja", "Über alles. Ja")]
	[InlineData("ru", "привет мир. как дела", "Привет мир. Как дела")]
	[InlineData("el", "ωραία. καλημέρα", "Ωραία. Καλημέρα")]
	public void CapitalizeSentences_CapitalizesOtherLanguages(
		string code,
		string text,
		string expected
	) => Languages.Get(code).CapitalizeSentences(text).ShouldBe(expected);

	[Theory]
	[InlineData("ja", "こんにちは。さようなら")]
	[InlineData("ko", "안녕하세요. 잘 가요")]
	[InlineData("zh", "你好。再见")]
	public void CapitalizeSentences_LeavesLanguagesWithoutCase(string code, string text) =>
		Languages.Get(code).CapitalizeSentences(text).ShouldBeSameAs(text);

	[Fact]
	public void CapitalizeSentences_ReturnsTheSameStringWhenNothingChanges()
	{
		string text = "Already fine. Nothing to do!";

		Languages.English.CapitalizeSentences(text).ShouldBeSameAs(text);
	}

	[Fact]
	public void CapitalizeSentences_HandlesManySentencesInOnePass()
	{
		string text = string.Concat(Enumerable.Repeat("it works. ", 5000));

		string result = Languages.English.CapitalizeSentences(text);

		result.ShouldBe(string.Concat(Enumerable.Repeat("It works. ", 5000)));
	}

	[Fact]
	public void CapitalizeSentences_UsesTheLanguageCultureNotTheCurrentOne() =>
		CultureScope
			.Run("tr-TR", () => Languages.English.CapitalizeSentences("istanbul. izmir"))
			.ShouldBe("Istanbul. Izmir");
}
