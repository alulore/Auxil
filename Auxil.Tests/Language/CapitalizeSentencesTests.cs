using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Capitalizing the first letter of every sentence.</summary>
public sealed class CapitalizeSentencesTests
{
	[Fact]
	public void CapitalizeSentences()
	{
		Cases.Each(
			(string text, string expected) =>
				Languages.English.CapitalizeSentences(text).ShouldBe(expected),
			[
				("\"hi,\" she said. \"yes.\"", "\"Hi,\" she said. \"Yes.\""),
				("'tis fine. it's ok", "'Tis fine. It's ok"),
				("Mr. smith is here.", "Mr. smith is here."),
				("hello. how are you? fine!", "Hello. How are you? Fine!"),
				("line one\nline two", "Line one\nLine two"),
				("line one\r\n\r\nline two", "Line one\r\n\r\nLine two"),
				("file.txt is here. check example.com", "File.txt is here. Check example.com"),
				("5 apples. 3 pears.", "5 apples. 3 pears."),
				("(see below). yes", "(See below). Yes"),
				("see a.com/?q=1 now", "See a.com/?q=1 now"),
				("\U0001F600 hello there. ok", "\U0001F600 Hello there. Ok"),
				("e.g. this one. and that", "E.g. this one. And that"),
				("", ""),
				("   ", "   "),
				("  indented. text", "  Indented. Text"),
				("wait... what", "Wait... What"),
				("pears etc. and more", "Pears etc. and more"),
				("at 5 p.m. on friday", "At 5 p.m. on friday"),
				("go. now. so did i. then", "Go. Now. So did i. Then"),
				("then mr. smith left.", "Then mr. smith left."),
				("then MR. smith left.", "Then MR. smith left."),
				("ask Col. sanders now", "Ask Col. sanders now"),
				("then Rep. smith said", "Then Rep. smith said"),
				("see A. smith", "See A. smith"),
				("it is 5 gb. then it ends", "It is 5 gb. Then it ends"),
				("ask dr. who. then leave", "Ask dr. who. Then leave"),
				("i said no. then left.", "I said no. Then left."),
				("use a tool, e.g. a saw. then stop", "Use a tool, e.g. a saw. Then stop"),
				("it was an ad. then we left.", "It was an ad. Then we left."),
				("ask the rep. then go", "Ask the rep. Then go"),
				("plan b. then we go.", "Plan b. Then we go."),
				(
					"mrs. jones and ms. lee left. then dr. no arrived.",
					"Mrs. jones and ms. lee left. Then dr. no arrived."
				),
			]
		);

		Cases.Each(
			(string code, string text, string expected) =>
				Languages.Get(code).CapitalizeSentences(text).ShouldBe(expected),
			[
				("de", "dr. müller kam. dann ging er", "Dr. müller kam. Dann ging er"),
				("de", "es ist z.b. so. dann", "Es ist z.b. so. Dann"),
				("fr", "c'est fini. puis il partit", "C'est fini. Puis il partit"),
				("fr", "éclair. über", "Éclair. Über"),
				("de", "über alles. ja", "Über alles. Ja"),
				("ru", "привет мир. как дела", "Привет мир. Как дела"),
				("el", "ωραία. καλημέρα", "Ωραία. Καλημέρα"),
			]
		);

		Cases.Each(
			(string code, string text) =>
				Languages.Get(code).CapitalizeSentences(text).ShouldBeSameAs(text),
			[("ja", "こんにちは。さようなら"), ("ko", "안녕하세요. 잘 가요"), ("zh", "你好。再见")]
		);

		string text2 = "Already fine. Nothing to do!";

		Languages.English.CapitalizeSentences(text2).ShouldBeSameAs(text2);

		string text3 = string.Concat(Enumerable.Repeat("it works. ", 5000));

		string result = Languages.English.CapitalizeSentences(text3);

		result.ShouldBe(string.Concat(Enumerable.Repeat("It works. ", 5000)));

		CultureScope
			.Run("tr-TR", () => Languages.English.CapitalizeSentences("istanbul. izmir"))
			.ShouldBe("Istanbul. Izmir");
	}

	[Fact]
	public void Sentences()
	{
		Languages
			.English.Sentences("It ended. Then MS. Smith left.")
			.ShouldBe(["It ended.", "Then MS.", "Smith left."]);
		Languages
			.English.Sentences("It ended. Then mr. Smith left.")
			.ShouldBe(["It ended.", "Then mr.", "Smith left."]);
	}
}
