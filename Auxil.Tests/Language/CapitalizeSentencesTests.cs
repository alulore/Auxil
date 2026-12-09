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
	[InlineData("then mr. smith left.", "Then mr. smith left.")]
	[InlineData("then MR. smith left.", "Then MR. smith left.")]
	[InlineData("ask Col. sanders now", "Ask Col. sanders now")]
	[InlineData("then Rep. smith said", "Then Rep. smith said")]
	[InlineData("see A. smith", "See A. smith")]
	[InlineData("it is 5 gb. then it ends", "It is 5 gb. Then it ends")]
	[InlineData("ask dr. who. then leave", "Ask dr. who. Then leave")]
	[InlineData("i said no. then left.", "I said no. Then left.")]
	[InlineData("use a tool, e.g. a saw. then stop", "Use a tool, e.g. a saw. Then stop")]
	[InlineData("it was an ad. then we left.", "It was an ad. Then we left.")]
	[InlineData("ask the rep. then go", "Ask the rep. Then go")]
	[InlineData("plan b. then we go.", "Plan b. Then we go.")]
	[InlineData(
		"mrs. jones and ms. lee left. then dr. no arrived.",
		"Mrs. jones and ms. lee left. Then dr. no arrived."
	)]
	public void CapitalizeSentences_CapitalizesEnglish(string text, string expected) =>
		Languages.English.CapitalizeSentences(text).ShouldBe(expected);

	[Theory]
	[InlineData("de", "dr. müller kam. dann ging er", "Dr. müller kam. Dann ging er")]
	[InlineData("de", "es ist z.b. so. dann", "Es ist z.b. so. Dann")]
	[InlineData("fr", "c'est fini. puis il partit", "C'est fini. Puis il partit")]
	public void CapitalizeSentences_MatchesAbbreviationsIgnoringCaseInOtherLanguages(
		string code,
		string text,
		string expected
	) => Languages.Get(code).CapitalizeSentences(text).ShouldBe(expected);

	[Fact]
	public void Sentences_StillMatchesAbbreviationsWithCase() =>
		Languages
			.English.Sentences("It ended. Then MS. Smith left.")
			.ShouldBe(["It ended.", "Then MS.", "Smith left."]);

	[Fact]
	public void Sentences_DoNotSuppressALowerCaseAbbreviationThatCldrListsCapitalized() =>
		Languages
			.English.Sentences("It ended. Then mr. Smith left.")
			.ShouldBe(["It ended.", "Then mr.", "Smith left."]);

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
