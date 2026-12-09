using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Japanese counters.</summary>
public sealed class JapaneseCountTests
{
	private static Japanese Japanese => Languages.Japanese;

	[Theory]
	[InlineData(3, "匹", "3匹")]
	[InlineData(0, "匹", "0匹")]
	[InlineData(1000, "匹", "1,000匹")]
	[InlineData(2, "本", "2本")]
	[InlineData(1, null, "1つ")]
	[InlineData(3, null, "3つ")]
	[InlineData(9, null, "9つ")]
	[InlineData(10, null, "10個")]
	[InlineData(0, null, "0個")]
	[InlineData(3, " ", "3つ")]
	public void Count_WritesDigitsAndTheCounter(long count, string? counter, string expected) =>
		Japanese.Count(count, new Noun("猫", Counter: counter)).ShouldBe(expected);

	[Theory]
	[InlineData(3, "匹", "三匹")]
	[InlineData(12, "匹", "十二匹")]
	[InlineData(20, "匹", "二十匹")]
	[InlineData(100, "本", "百本")]
	[InlineData(10000, "枚", "一万枚")]
	[InlineData(0, "匹", "〇匹")]
	[InlineData(5, null, "五つ")]
	[InlineData(10, null, "十個")]
	public void CountInWords_WritesKanjiAndTheCounter(
		long count,
		string? counter,
		string expected
	) => Japanese.CountInWords(count, new Noun("猫", Counter: counter)).ShouldBe(expected);

	[Fact]
	public void Count_RejectsANegativeCount() =>
		Should.Throw<ArgumentOutOfRangeException>(() =>
			Japanese.Count(-1, new Noun("猫", Counter: "匹"))
		);

	[Fact]
	public void CountInWords_RejectsANegativeCount() =>
		Should.Throw<ArgumentOutOfRangeException>(() =>
			Japanese.CountInWords(-1, new Noun("猫", Counter: "匹"))
		);

	[Fact]
	public void Count_RejectsAnEmptyNoun() =>
		Should.Throw<ArgumentException>(() => Japanese.Count(1, new Noun("")));
}
