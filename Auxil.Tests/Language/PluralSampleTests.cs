namespace Auxil.Tests.Language;

/// <summary>Every CLDR plural and ordinal sample must land in its own category.</summary>
public sealed class PluralSampleTests
{
	[Theory]
	[InlineData("en")]
	[InlineData("fr")]
	[InlineData("de")]
	[InlineData("ru")]
	[InlineData("el")]
	[InlineData("ja")]
	[InlineData("ko")]
	[InlineData("zh")]
	public void CardinalSamples_LandInTheirCategory(string code) =>
		PluralSampleChecks.Run(code, false).Mismatches.ShouldBeEmpty();

	[Theory]
	[InlineData("en")]
	[InlineData("fr")]
	[InlineData("de")]
	[InlineData("ru")]
	[InlineData("el")]
	[InlineData("ja")]
	[InlineData("ko")]
	[InlineData("zh")]
	public void OrdinalSamples_LandInTheirCategory(string code) =>
		PluralSampleChecks.Run(code, true).Mismatches.ShouldBeEmpty();

	[Theory]
	[InlineData("en", false, 20)]
	[InlineData("en", true, 20)]
	[InlineData("fr", false, 20)]
	[InlineData("ru", false, 40)]
	[InlineData("ja", false, 15)]
	public void SampleData_HasRealSamples(string code, bool ordinal, int atLeast) =>
		PluralSampleChecks.Run(code, ordinal).Checked.ShouldBeGreaterThanOrEqualTo(atLeast);
}
