using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Splitting text into sentences.</summary>
public sealed class SentenceSplitTests
{
	[Theory]
	[InlineData("Hello world. How are you?", 2)]
	[InlineData("Hello world", 1)]
	[InlineData("Wow! Really? Amazing.", 3)]
	[InlineData("", 0)]
	[InlineData("   ", 0)]
	[InlineData("Mr. Smith went home.", 1)]
	[InlineData("I met Dr. Jones. He was kind.", 2)]
	[InlineData("Bring fruit, e.g. apples. Then go.", 2)]
	[InlineData("3.5 apples cost 2.50. Done.", 2)]
	[InlineData("Visit example.com now. Thanks.", 2)]
	[InlineData("Is this it. yes", 1)]
	[InlineData("Go. Now.", 2)]
	[InlineData("So did I. Then we left.", 2)]
	[InlineData("Ok. Fine. Is it? In. On. Up.", 6)]
	[InlineData("A. Smith left.", 1)]
	[InlineData("Buy pears etc. and more. Then go.", 2)]
	[InlineData("Be there at 5 p.m. on friday.", 1)]
	[InlineData("Line one\nLine two", 2)]
	[InlineData("no final stop\nsecond line", 2)]
	[InlineData("a\n\nb", 2)]
	[InlineData("one\r\ntwo\r\nthree", 3)]
	[InlineData("Mr.\nSmith", 2)]
	[InlineData("He said \"Stop.\" Then he left.", 2)]
	public void CountSentences_CountsEnglishSentences(string text, int expected) =>
		Languages.English.CountSentences(text).ShouldBe(expected);

	[Theory]
	[InlineData("de", "Das ist z.B. ein Hund. Fertig.", 2)]
	[InlineData("de", "Das war ein Test. Fertig.", 2)]
	[InlineData("de", "Herr Dr. Müller kam. Er ging.", 2)]
	[InlineData("fr", "M. Dupont est là. Il part.", 2)]
	[InlineData("ru", "Он живёт на ул. Ленина. Это далеко.", 2)]
	[InlineData("ja", "今日は晴れです。明日は雨です。", 2)]
	[InlineData("zh", "你好。再见！", 2)]
	[InlineData("ko", "안녕하세요. 잘 가요.", 2)]
	[InlineData("el", "Καλημέρα. Τι κάνεις;", 2)]
	public void CountSentences_CountsTheOtherLanguages(string code, string text, int expected) =>
		Languages.Get(code).CountSentences(text).ShouldBe(expected);

	[Fact]
	public void Sentences_AreTrimmed() =>
		Languages.English.Sentences("  Hello.   World.  ").ShouldBe(["Hello.", "World."]);

	[Fact]
	public void Sentences_KeepAnAbbreviationInsideItsSentence() =>
		Languages
			.English.Sentences("Mr. Smith went home. Dr. Who stayed.")
			.ShouldBe(["Mr. Smith went home.", "Dr. Who stayed."]);

	[Fact]
	public void Sentences_DoNotSuppressAWordThatEndsLikeAnAbbreviation() =>
		Languages.English.Sentences("Say hello. Then go.").ShouldBe(["Say hello.", "Then go."]);

	[Fact]
	public void Sentences_SplitLinesWithoutPunctuation() =>
		Languages
			.English.Sentences("first line\nsecond line\n\nthird")
			.ShouldBe(["first line", "second line", "third"]);

	[Theory]
	[InlineData("Hello. World. Again.")]
	[InlineData("Mr. Smith went home.  Then  he slept.")]
	[InlineData("  padded.  ")]
	public void SentenceRanges_AreTheSameSentencesAsSentences(string text) =>
		WordRangeProbe
			.SentenceRanges(Languages.English, text)
			.Select(r => text[r])
			.ShouldBe(Languages.English.Sentences(text));

	[Fact]
	public void SentenceRanges_AllocateNothing() =>
		WordRangeProbe
			.AllocatedSentenceBytes(Languages.English, "Mr. Smith went home. He slept.\nThe end!")
			.ShouldBe(0);

	[Fact]
	public void CountSentences_EqualsTheNumberOfSentences() =>
		Languages
			.English.CountSentences("A. B.\n\n  \nC. Mr. D e.g. f")
			.ShouldBe(Languages.English.Sentences("A. B.\n\n  \nC. Mr. D e.g. f").Count);
}
