using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Chinese measure words, with 两 for 2.</summary>
public sealed class ChineseCountTests
{
	private static Chinese Chinese => Languages.Chinese;

	[Theory]
	[InlineData(3, "猫", "只", "3只猫")]
	[InlineData(2, "猫", "只", "2只猫")]
	[InlineData(2, "人", null, "2个人")]
	[InlineData(0, "人", null, "0个人")]
	[InlineData(1000, "苹果", null, "1,000个苹果")]
	[InlineData(5, "人", " ", "5个人")]
	public void Count_WritesDigitsCounterAndNoun(
		long count,
		string text,
		string? counter,
		string expected
	) => Chinese.Count(count, new Noun(text, Counter: counter)).ShouldBe(expected);

	[Theory]
	[InlineData(3, "猫", "只", "三只猫")]
	[InlineData(1, "人", null, "一个人")]
	[InlineData(0, "人", null, "零个人")]
	[InlineData(10, "人", null, "十个人")]
	[InlineData(12, "猫", "只", "十二只猫")]
	[InlineData(20, "猫", "只", "二十只猫")]
	[InlineData(22, "人", null, "二十二个人")]
	[InlineData(102, "人", null, "一百零二个人")]
	public void CountInWords_WritesNumeralsCounterAndNoun(
		long count,
		string text,
		string? counter,
		string expected
	) => Chinese.CountInWords(count, new Noun(text, Counter: counter)).ShouldBe(expected);

	[Theory]
	[InlineData(2, "两只猫")]
	[InlineData(200, "两百只猫")]
	[InlineData(202, "两百零二只猫")]
	[InlineData(1200, "一千两百只猫")]
	[InlineData(2000, "两千只猫")]
	[InlineData(2200, "两千两百只猫")]
	[InlineData(20000, "两万只猫")]
	[InlineData(22000, "两万两千只猫")]
	[InlineData(200000, "二十万只猫")]
	[InlineData(200000000, "两亿只猫")]
	public void CountInWords_WritesLiangForATwoBeforeAUnit(long count, string expected) =>
		Chinese.CountInWords(count, new Noun("猫", Counter: "只")).ShouldBe(expected);

	[Fact]
	public void CountInWords_UsesLiangWithTheDefaultCounter() =>
		Chinese.CountInWords(2, new Noun("人")).ShouldBe("两个人");

	[Fact]
	public void Count_RejectsANegativeCount() =>
		Should.Throw<ArgumentOutOfRangeException>(() => Chinese.Count(-2, new Noun("人")));

	[Fact]
	public void CountInWords_RejectsANegativeCount() =>
		Should.Throw<ArgumentOutOfRangeException>(() => Chinese.CountInWords(-2, new Noun("人")));

	[Fact]
	public void Count_RejectsAnEmptyNoun() =>
		Should.Throw<ArgumentException>(() => Chinese.Count(1, new Noun(" ")));
}
