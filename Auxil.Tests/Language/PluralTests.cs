using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Plural categories on known numbers, including visible decimals.</summary>
public sealed class PluralTests
{
	[Fact]
	public void English()
	{
		Cases.Each(
			(long count, PluralCategory expected) =>
				Languages.English.PluralOf(count).ShouldBe(expected),
			[
				(0, PluralCategory.Other),
				(1, PluralCategory.One),
				(2, PluralCategory.Other),
				(-1, PluralCategory.One),
			]
		);

		Cases.Each(
			(string text, PluralCategory expected) =>
				Languages
					.English.PluralOf(
						decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture)
					)
					.ShouldBe(expected),
			[
				("1", PluralCategory.One),
				("1.0", PluralCategory.Other),
				("1.00", PluralCategory.Other),
				("0.5", PluralCategory.Other),
				("-1", PluralCategory.One),
			]
		);

		Cases.Each(
			(long number, PluralCategory expected) =>
				Languages.English.OrdinalPluralOf(number).ShouldBe(expected),
			[
				(1, PluralCategory.One),
				(2, PluralCategory.Two),
				(3, PluralCategory.Few),
				(4, PluralCategory.Other),
				(11, PluralCategory.Other),
				(12, PluralCategory.Other),
				(13, PluralCategory.Other),
				(21, PluralCategory.One),
				(22, PluralCategory.Two),
				(23, PluralCategory.Few),
				(111, PluralCategory.Other),
				(112, PluralCategory.Other),
			]
		);
	}

	[Fact]
	public void French_Cardinal() =>
		Cases.Each(
			(long count, PluralCategory expected) =>
				Languages.French.PluralOf(count).ShouldBe(expected),
			[
				(0, PluralCategory.One),
				(1, PluralCategory.One),
				(2, PluralCategory.Other),
				(1000000, PluralCategory.Many),
			]
		);

	[Fact]
	public void Russian()
	{
		Cases.Each(
			(long count, PluralCategory expected) =>
				Languages.Russian.PluralOf(count).ShouldBe(expected),
			[
				(1, PluralCategory.One),
				(2, PluralCategory.Few),
				(5, PluralCategory.Many),
				(11, PluralCategory.Many),
				(21, PluralCategory.One),
				(22, PluralCategory.Few),
				(112, PluralCategory.Many),
				(0, PluralCategory.Many),
			]
		);

		Languages.Russian.PluralOf(1.5m).ShouldBe(PluralCategory.Other);
	}

	[Fact]
	public void EastAsianLanguages_AlwaysOther() =>
		Cases.Each(
			(string code) => Languages.Get(code).PluralOf(1).ShouldBe(PluralCategory.Other),
			["ja", "ko", "zh"]
		);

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
