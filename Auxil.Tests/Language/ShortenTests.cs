using System.Globalization;
using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Shortening text to a number of graphemes.</summary>
public sealed class ShortenTests
{
	private const string FAMILY = "\U0001F468‍\U0001F469‍\U0001F467";
	private const string FLAGS = "\U0001F1E9\U0001F1EA\U0001F1EB\U0001F1F7\U0001F1EE\U0001F1F9";
	private const string ACCENTED = "ééééé";

	[Fact]
	public void Shorten()
	{
		Cases.Each(
			(string text, int maxLength, string expected) =>
				Languages.English.Shorten(text, maxLength).ShouldBe(expected),
			[
				("Hello wonderful world", 10, "Hello…"),
				("Hello world", 10, "Hello…"),
				("Hello, world foo", 9, "Hello…"),
				("Supercalifragilistic is long", 8, "Superca…"),
				("Hello wonderful world", 17, "Hello wonderful…"),
				("Hello wonderful world", 1, "…"),
				("   Supercalifragilistic", 6, "   Su…"),
			]
		);

		Cases.Each(
			(string text, int maxLength) =>
				Languages.English.Shorten(text, maxLength).ShouldBeSameAs(text),
			[("Hello world", 11), ("Hello world", 50), ("", 1), ("a", 1)]
		);

		Languages.English.Shorten("I met a well-known man", 14).ShouldBe("I met a…");
		Languages.English.Shorten("Hello wonderful world", 10, "...").ShouldBe("Hello...");
		Languages.English.Shorten("Hello world", 7, "").ShouldBe("Hello");
		Languages.English.Shorten("Hello wonderful world", 8, "..").ShouldBe("Hello..");

		Cases.Each(
			(int maxLength) =>
				Should.Throw<ArgumentOutOfRangeException>(() =>
					Languages.English.Shorten("Hello", maxLength)
				),
			[0, -1]
		);

		Should.Throw<ArgumentOutOfRangeException>(() =>
			Languages.English.Shorten("Hello world", 2, "...")
		);
		Languages
			.English.Shorten(FAMILY + FAMILY + FAMILY + FAMILY, 3)
			.ShouldBe(FAMILY + FAMILY + "…");
		Languages.English.Shorten(FLAGS + FLAGS, 3).ShouldBe(FLAGS[..8] + "…");
		Languages.English.Shorten(ACCENTED, 3).ShouldBe(ACCENTED[..4] + "…");
		Languages.English.Shorten("a\U0001F600b\U0001F600c", 3).ShouldBe("a\U0001F600…");
		new StringInfo(
			Languages.English.Shorten("Hi " + FAMILY + " there family", 12)
		).LengthInTextElements.ShouldBe(11);

		Cases.Each(
			(string code, string text, int maxLength, string expected) =>
				Languages.Get(code).Shorten(text, maxLength).ShouldBe(expected),
			[
				("zh", "今天天气很好我们去公园玩吧", 6, "今天天气很…"),
				("ja", "コンピュータを買いました", 6, "コンピュー…"),
				("ko", "안녕하세요 세계 사람들", 8, "안녕하세요…"),
			]
		);
	}
}
