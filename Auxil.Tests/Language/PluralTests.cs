using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Plural categories on known numbers, including visible decimals.</summary>
public sealed class PluralTests
{
	[Theory]
	[InlineData(0, PluralCategory.Other)]
	[InlineData(1, PluralCategory.One)]
	[InlineData(2, PluralCategory.Other)]
	[InlineData(-1, PluralCategory.One)]
	public void English_Cardinal(long count, PluralCategory expected) =>
		Languages.English.PluralOf(count).ShouldBe(expected);

	[Theory]
	[InlineData("1", PluralCategory.One)]
	[InlineData("1.0", PluralCategory.Other)]
	[InlineData("1.00", PluralCategory.Other)]
	[InlineData("0.5", PluralCategory.Other)]
	[InlineData("-1", PluralCategory.One)]
	public void English_DecimalKeepsTrailingZeros(string text, PluralCategory expected) =>
		Languages
			.English.PluralOf(
				decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture)
			)
			.ShouldBe(expected);

	[Theory]
	[InlineData(0, PluralCategory.One)]
	[InlineData(1, PluralCategory.One)]
	[InlineData(2, PluralCategory.Other)]
	[InlineData(1000000, PluralCategory.Many)]
	public void French_Cardinal(long count, PluralCategory expected) =>
		Languages.French.PluralOf(count).ShouldBe(expected);

	[Theory]
	[InlineData(1, PluralCategory.One)]
	[InlineData(2, PluralCategory.Few)]
	[InlineData(5, PluralCategory.Many)]
	[InlineData(11, PluralCategory.Many)]
	[InlineData(21, PluralCategory.One)]
	[InlineData(22, PluralCategory.Few)]
	[InlineData(112, PluralCategory.Many)]
	[InlineData(0, PluralCategory.Many)]
	public void Russian_Cardinal(long count, PluralCategory expected) =>
		Languages.Russian.PluralOf(count).ShouldBe(expected);

	[Fact]
	public void Russian_FractionIsOther() =>
		Languages.Russian.PluralOf(1.5m).ShouldBe(PluralCategory.Other);

	[Theory]
	[InlineData(1, PluralCategory.One)]
	[InlineData(2, PluralCategory.Two)]
	[InlineData(3, PluralCategory.Few)]
	[InlineData(4, PluralCategory.Other)]
	[InlineData(11, PluralCategory.Other)]
	[InlineData(12, PluralCategory.Other)]
	[InlineData(13, PluralCategory.Other)]
	[InlineData(21, PluralCategory.One)]
	[InlineData(22, PluralCategory.Two)]
	[InlineData(23, PluralCategory.Few)]
	[InlineData(111, PluralCategory.Other)]
	[InlineData(112, PluralCategory.Other)]
	public void English_Ordinal(long number, PluralCategory expected) =>
		Languages.English.OrdinalPluralOf(number).ShouldBe(expected);

	[Theory]
	[InlineData("ja")]
	[InlineData("ko")]
	[InlineData("zh")]
	public void EastAsianLanguages_AlwaysOther(string code) =>
		Languages.Get(code).PluralOf(1).ShouldBe(PluralCategory.Other);

	[Fact]
	public void LargeDecimals_DoNotOverflow() =>
		Languages.English.PluralOf(decimal.MaxValue).ShouldBe(PluralCategory.Other);

	[Fact]
	public void LongMinValue_UsesItsAbsoluteValue() =>
		Languages.English.PluralOf(long.MinValue).ShouldBe(PluralCategory.Other);

	[Fact]
	public void DecimalWithManyFractionDigits_Works() =>
		Languages.English.PluralOf(1.0000000000000000000000000001m).ShouldBe(PluralCategory.Other);
}
