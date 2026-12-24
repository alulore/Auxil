using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Chinese measure words, with 两 for 2.</summary>
public sealed class ChineseCountTests
{
	private static Chinese Chinese => Languages.Chinese;

	[Fact]
	public void Count()
	{
		Cases.Each(
			(long count, string text, string? counter, string expected) =>
				Chinese.Count(count, new Noun(text, Counter: counter)).ShouldBe(expected),
			[
				(3, "猫", "只", "3只猫"),
				(2, "猫", "只", "2只猫"),
				(2, "人", null, "2个人"),
				(0, "人", null, "0个人"),
				(1000, "苹果", null, "1,000个苹果"),
				(5, "人", " ", "5个人"),
			]
		);

		Should.Throw<ArgumentOutOfRangeException>(() => Chinese.Count(-2, new Noun("人")));
		Should.Throw<ArgumentException>(() => Chinese.Count(1, new Noun(" ")));
	}

	[Fact]
	public void CountInWords()
	{
		Cases.Each(
			(long count, string text, string? counter, string expected) =>
				Chinese.CountInWords(count, new Noun(text, Counter: counter)).ShouldBe(expected),
			[
				(3, "猫", "只", "三只猫"),
				(1, "人", null, "一个人"),
				(0, "人", null, "零个人"),
				(10, "人", null, "十个人"),
				(12, "猫", "只", "十二只猫"),
				(20, "猫", "只", "二十只猫"),
				(22, "人", null, "二十二个人"),
				(102, "人", null, "一百零二个人"),
			]
		);

		Cases.Each(
			(long count, string expected) =>
				Chinese.CountInWords(count, new Noun("猫", Counter: "只")).ShouldBe(expected),
			[
				(2, "两只猫"),
				(200, "两百只猫"),
				(202, "两百零二只猫"),
				(1200, "一千两百只猫"),
				(2000, "两千只猫"),
				(2200, "两千两百只猫"),
				(20000, "两万只猫"),
				(22000, "两万两千只猫"),
				(200000, "二十万只猫"),
				(200000000, "两亿只猫"),
			]
		);

		Chinese.CountInWords(2, new Noun("人")).ShouldBe("两个人");
		Should.Throw<ArgumentOutOfRangeException>(() => Chinese.CountInWords(-2, new Noun("人")));
	}
}
