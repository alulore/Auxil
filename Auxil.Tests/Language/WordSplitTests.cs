using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Splitting text into words.</summary>
public sealed class WordSplitTests
{
	[Fact]
	public void Words()
	{
		Cases.Each(
			(string text, string[] expected) => Languages.English.Words(text).ShouldBe(expected),
			[
				("hello world", ["hello", "world"]),
				("hello, world!", ["hello", "world"]),
				("hello  world", ["hello", "world"]),
				("Mr. Smith went home.", ["Mr", "Smith", "went", "home"]),
				("well-known", ["well-known"]),
				("well‐known", ["well‐known"]),
				("well‑known", ["well‑known"]),
				("mother-in-law", ["mother-in-law"]),
				("pre- and post-war", ["pre", "and", "post-war"]),
				("well—maybe", ["well", "maybe"]),
				("a - b", ["a", "b"]),
				("- hello -", ["hello"]),
				("COVID-19 3-4", ["COVID", "19", "3", "4"]),
				("don't—stop", ["don't", "stop"]),
				("it’s o'clock", ["it’s", "o'clock"]),
				("‘curly’", ["curly"]),
				("rock-n-roll ' -", ["rock-n-roll"]),
				("'tis Jones'", ["tis", "Jones"]),
				("3.14 and 1,000", ["3.14", "and", "1,000"]),
				("snake_case", ["snake_case"]),
				("hi \U0001F600 there", ["hi", "there"]),
				("hello123", ["hello123"]),
				("", []),
				("   ", []),
				("...!!! ---", []),
			]
		);

		Cases.Each(
			(string code, string text, string[] expected) =>
				Languages.Get(code).Words(text).ShouldBe(expected),
			[
				("de", "Straße ist schön", ["Straße", "ist", "schön"]),
				("fr", "l'avion est là", ["l'avion", "est", "là"]),
				("ru", "привет, мир", ["привет", "мир"]),
				("el", "καλημέρα κόσμε", ["καλημέρα", "κόσμε"]),
				("ko", "안녕하세요 세계", ["안녕하세요", "세계"]),
				("ja", "今日は晴れ", ["今", "日", "は", "晴", "れ"]),
				("ja", "コンピュータを買う", ["コンピュータ", "を", "買", "う"]),
				("zh", "我爱你。", ["我", "爱", "你"]),
			]
		);

		Languages.English.Words("a\ud800b \udc00c").ShouldBe(["a", "b", "c"]);
	}

	[Fact]
	public void WordRanges()
	{
		Cases.Each(
			(string text) =>
				WordRangeProbe
					.Substrings(Languages.English, text)
					.ShouldBe(Languages.English.Words(text)),
			["hello, well-known world!", "don't—stop it’s", "今日は晴れ"]
		);

		WordRangeProbe.Ranges(Languages.English, "ab, cd-ef").ShouldBe([0..2, 4..9]);
		WordRangeProbe
			.AllocatedBytes(Languages.English, "Hello, well-known world. Don't panic! It’s 3.14.")
			.ShouldBe(0);
	}
}
