using System.Globalization;
using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Shortening text to a number of graphemes.</summary>
public sealed class ShortenTests
{
	private const string FAMILY = "\U0001F468‍\U0001F469‍\U0001F467";
	private const string FLAGS = "\U0001F1E9\U0001F1EA\U0001F1EB\U0001F1F7\U0001F1EE\U0001F1F9";
	private const string ACCENTED = "ééééé";

	[Theory]
	[InlineData("Hello wonderful world", 10, "Hello…")]
	[InlineData("Hello world", 10, "Hello…")]
	[InlineData("Hello, world foo", 9, "Hello…")]
	[InlineData("Supercalifragilistic is long", 8, "Superca…")]
	[InlineData("Hello wonderful world", 17, "Hello wonderful…")]
	[InlineData("Hello wonderful world", 1, "…")]
	[InlineData("   Supercalifragilistic", 6, "   Su…")]
	public void Shorten_CutsAtTheLastWordThatFits(string text, int maxLength, string expected) =>
		Languages.English.Shorten(text, maxLength).ShouldBe(expected);

	[Theory]
	[InlineData("Hello world", 11)]
	[InlineData("Hello world", 50)]
	[InlineData("", 1)]
	[InlineData("a", 1)]
	public void Shorten_ReturnsTextThatFitsUnchanged(string text, int maxLength) =>
		Languages.English.Shorten(text, maxLength).ShouldBeSameAs(text);

	[Fact]
	public void Shorten_NeverCutsAHyphenatedWord() =>
		Languages.English.Shorten("I met a well-known man", 14).ShouldBe("I met a…");

	[Fact]
	public void Shorten_UsesACustomEllipsis() =>
		Languages.English.Shorten("Hello wonderful world", 10, "...").ShouldBe("Hello...");

	[Fact]
	public void Shorten_AllowsNoEllipsis() =>
		Languages.English.Shorten("Hello world", 7, "").ShouldBe("Hello");

	[Fact]
	public void Shorten_CountsAMultiCharacterEllipsis() =>
		Languages.English.Shorten("Hello wonderful world", 8, "..").ShouldBe("Hello..");

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	public void Shorten_RejectsALimitSmallerThanTheEllipsis(int maxLength) =>
		Should.Throw<ArgumentOutOfRangeException>(() =>
			Languages.English.Shorten("Hello", maxLength)
		);

	[Fact]
	public void Shorten_RejectsALimitSmallerThanALongEllipsis() =>
		Should.Throw<ArgumentOutOfRangeException>(() =>
			Languages.English.Shorten("Hello world", 2, "...")
		);

	[Fact]
	public void Shorten_NeverSplitsAFamilyEmoji() =>
		Languages
			.English.Shorten(FAMILY + FAMILY + FAMILY + FAMILY, 3)
			.ShouldBe(FAMILY + FAMILY + "…");

	[Fact]
	public void Shorten_NeverSplitsAFlagPair() =>
		Languages.English.Shorten(FLAGS + FLAGS, 3).ShouldBe(FLAGS[..8] + "…");

	[Fact]
	public void Shorten_NeverSplitsABaseAndItsCombiningMark() =>
		Languages.English.Shorten(ACCENTED, 3).ShouldBe(ACCENTED[..4] + "…");

	[Fact]
	public void Shorten_NeverSplitsASurrogatePair() =>
		Languages.English.Shorten("a\U0001F600b\U0001F600c", 3).ShouldBe("a\U0001F600…");

	[Fact]
	public void Shorten_CountsGraphemesNotCharacters() =>
		new StringInfo(
			Languages.English.Shorten("Hi " + FAMILY + " there family", 12)
		).LengthInTextElements.ShouldBe(11);

	[Theory]
	[InlineData("zh", "今天天气很好我们去公园玩吧", 6, "今天天气很…")]
	[InlineData("ja", "コンピュータを買いました", 6, "コンピュー…")]
	[InlineData("ko", "안녕하세요 세계 사람들", 8, "안녕하세요…")]
	public void Shorten_CutsEastAsianText(
		string code,
		string text,
		int maxLength,
		string expected
	) => Languages.Get(code).Shorten(text, maxLength).ShouldBe(expected);
}
