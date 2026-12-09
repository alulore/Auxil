using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Splitting text into words.</summary>
public sealed class WordSplitTests
{
	[Theory]
	[InlineData("hello world", new[] { "hello", "world" })]
	[InlineData("hello, world!", new[] { "hello", "world" })]
	[InlineData("hello  world", new[] { "hello", "world" })]
	[InlineData("Mr. Smith went home.", new[] { "Mr", "Smith", "went", "home" })]
	[InlineData("well-known", new[] { "well-known" })]
	[InlineData("well‐known", new[] { "well‐known" })]
	[InlineData("well‑known", new[] { "well‑known" })]
	[InlineData("mother-in-law", new[] { "mother-in-law" })]
	[InlineData("pre- and post-war", new[] { "pre", "and", "post-war" })]
	[InlineData("well—maybe", new[] { "well", "maybe" })]
	[InlineData("a - b", new[] { "a", "b" })]
	[InlineData("- hello -", new[] { "hello" })]
	[InlineData("COVID-19 3-4", new[] { "COVID", "19", "3", "4" })]
	[InlineData("don't—stop", new[] { "don't", "stop" })]
	[InlineData("it’s o'clock", new[] { "it’s", "o'clock" })]
	[InlineData("‘curly’", new[] { "curly" })]
	[InlineData("rock-n-roll ' -", new[] { "rock-n-roll" })]
	[InlineData("'tis Jones'", new[] { "tis", "Jones" })]
	[InlineData("3.14 and 1,000", new[] { "3.14", "and", "1,000" })]
	[InlineData("snake_case", new[] { "snake_case" })]
	[InlineData("hi \U0001F600 there", new[] { "hi", "there" })]
	[InlineData("hello123", new[] { "hello123" })]
	[InlineData("", new string[0])]
	[InlineData("   ", new string[0])]
	[InlineData("...!!! ---", new string[0])]
	public void Words_SplitsEnglishText(string text, string[] expected) =>
		Languages.English.Words(text).ShouldBe(expected);

	[Theory]
	[InlineData("de", "Straße ist schön", new[] { "Straße", "ist", "schön" })]
	[InlineData("fr", "l'avion est là", new[] { "l'avion", "est", "là" })]
	[InlineData("ru", "привет, мир", new[] { "привет", "мир" })]
	[InlineData("el", "καλημέρα κόσμε", new[] { "καλημέρα", "κόσμε" })]
	[InlineData("ko", "안녕하세요 세계", new[] { "안녕하세요", "세계" })]
	public void Words_SplitsTheOtherSpacedLanguages(string code, string text, string[] expected) =>
		Languages.Get(code).Words(text).ShouldBe(expected);

	[Theory]
	[InlineData("ja", "今日は晴れ", new[] { "今", "日", "は", "晴", "れ" })]
	[InlineData("ja", "コンピュータを買う", new[] { "コンピュータ", "を", "買", "う" })]
	[InlineData("zh", "我爱你。", new[] { "我", "爱", "你" })]
	public void Words_FallBackToCharactersForJapaneseAndChinese(
		string code,
		string text,
		string[] expected
	) => Languages.Get(code).Words(text).ShouldBe(expected);

	[Fact]
	public void Words_ToleratesALoneSurrogate() =>
		Languages.English.Words("a\ud800b \udc00c").ShouldBe(["a", "b", "c"]);

	[Theory]
	[InlineData("hello, well-known world!")]
	[InlineData("don't—stop it’s")]
	[InlineData("今日は晴れ")]
	public void WordRanges_AreTheSameWordsAsWords(string text) =>
		WordRangeProbe.Substrings(Languages.English, text).ShouldBe(Languages.English.Words(text));

	[Fact]
	public void WordRanges_PointIntoTheText() =>
		WordRangeProbe.Ranges(Languages.English, "ab, cd-ef").ShouldBe([0..2, 4..9]);

	[Fact]
	public void WordRanges_AllocateNothing() =>
		WordRangeProbe
			.AllocatedBytes(Languages.English, "Hello, well-known world. Don't panic! It’s 3.14.")
			.ShouldBe(0);
}
