using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Splitting text into sentences.</summary>
public sealed class SentenceSplitTests
{
	[Fact]
	public void CountSentences()
	{
		Cases.Each(
			(string text, int expected) =>
				Languages.English.CountSentences(text).ShouldBe(expected),
			[
				("Hello world. How are you?", 2),
				("Hello world", 1),
				("Wow! Really? Amazing.", 3),
				("", 0),
				("   ", 0),
				("Mr. Smith went home.", 1),
				("I met Dr. Jones. He was kind.", 2),
				("Bring fruit, e.g. apples. Then go.", 2),
				("3.5 apples cost 2.50. Done.", 2),
				("Visit example.com now. Thanks.", 2),
				("Is this it. yes", 1),
				("Go. Now.", 2),
				("So did I. Then we left.", 2),
				("Ok. Fine. Is it? In. On. Up.", 6),
				("A. Smith left.", 1),
				("Buy pears etc. and more. Then go.", 2),
				("Be there at 5 p.m. on friday.", 1),
				("Line one\nLine two", 2),
				("no final stop\nsecond line", 2),
				("a\n\nb", 2),
				("one\r\ntwo\r\nthree", 3),
				("Mr.\nSmith", 2),
				("He said \"Stop.\" Then he left.", 2),
			]
		);

		Cases.Each(
			(string code, string text, int expected) =>
				Languages.Get(code).CountSentences(text).ShouldBe(expected),
			[
				("de", "Das ist z.B. ein Hund. Fertig.", 2),
				("de", "Das war ein Test. Fertig.", 2),
				("de", "Herr Dr. Müller kam. Er ging.", 2),
				("fr", "M. Dupont est là. Il part.", 2),
				("ru", "Он живёт на ул. Ленина. Это далеко.", 2),
				("ja", "今日は晴れです。明日は雨です。", 2),
				("zh", "你好。再见！", 2),
				("ko", "안녕하세요. 잘 가요.", 2),
				("el", "Καλημέρα. Τι κάνεις;", 2),
			]
		);

		Languages
			.English.CountSentences("A. B.\n\n  \nC. Mr. D e.g. f")
			.ShouldBe(Languages.English.Sentences("A. B.\n\n  \nC. Mr. D e.g. f").Count);
	}

	[Fact]
	public void Sentences()
	{
		Languages.English.Sentences("  Hello.   World.  ").ShouldBe(["Hello.", "World."]);
		Languages
			.English.Sentences("Mr. Smith went home. Dr. Who stayed.")
			.ShouldBe(["Mr. Smith went home.", "Dr. Who stayed."]);
		Languages.English.Sentences("Say hello. Then go.").ShouldBe(["Say hello.", "Then go."]);
		Languages
			.English.Sentences("first line\nsecond line\n\nthird")
			.ShouldBe(["first line", "second line", "third"]);
	}

	[Fact]
	public void SentenceRanges()
	{
		Cases.Each(
			(string text) =>
				WordRangeProbe
					.SentenceRanges(Languages.English, text)
					.Select(r => text[r])
					.ShouldBe(Languages.English.Sentences(text)),
			["Hello. World. Again.", "Mr. Smith went home.  Then  he slept.", "  padded.  "]
		);

		WordRangeProbe
			.AllocatedSentenceBytes(Languages.English, "Mr. Smith went home. He slept.\nThe end!")
			.ShouldBe(0);
	}
}
