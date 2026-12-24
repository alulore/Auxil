using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Japanese counters.</summary>
public sealed class JapaneseCountTests
{
	private static Japanese Japanese => Languages.Japanese;

	[Fact]
	public void Count()
	{
		Cases.Each(
			(long count, string? counter, string expected) =>
				Japanese.Count(count, new Noun("猫", Counter: counter)).ShouldBe(expected),
			[
				(3, "匹", "3匹"),
				(0, "匹", "0匹"),
				(1000, "匹", "1,000匹"),
				(2, "本", "2本"),
				(1, null, "1つ"),
				(3, null, "3つ"),
				(9, null, "9つ"),
				(10, null, "10個"),
				(0, null, "0個"),
				(3, " ", "3つ"),
			]
		);

		Should.Throw<ArgumentOutOfRangeException>(() =>
			Japanese.Count(-1, new Noun("猫", Counter: "匹"))
		);
		Should.Throw<ArgumentException>(() => Japanese.Count(1, new Noun("")));
	}

	[Fact]
	public void CountInWords()
	{
		Cases.Each(
			(long count, string? counter, string expected) =>
				Japanese.CountInWords(count, new Noun("猫", Counter: counter)).ShouldBe(expected),
			[
				(3, "匹", "三匹"),
				(12, "匹", "十二匹"),
				(20, "匹", "二十匹"),
				(100, "本", "百本"),
				(10000, "枚", "一万枚"),
				(0, "匹", "〇匹"),
				(5, null, "五つ"),
				(10, null, "十個"),
			]
		);

		Should.Throw<ArgumentOutOfRangeException>(() =>
			Japanese.CountInWords(-1, new Noun("猫", Counter: "匹"))
		);
	}
}
