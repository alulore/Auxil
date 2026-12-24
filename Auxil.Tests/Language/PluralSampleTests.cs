namespace Auxil.Tests.Language;

/// <summary>Every CLDR plural and ordinal sample must land in its own category.</summary>
public sealed class PluralSampleTests
{
	[Fact]
	public void LandInTheirCategory()
	{
		Cases.Each(
			(string code) => PluralSampleChecks.Run(code, false).Mismatches.ShouldBeEmpty(),
			["en", "fr", "de", "ru", "el", "ja", "ko", "zh"]
		);

		Cases.Each(
			(string code) => PluralSampleChecks.Run(code, true).Mismatches.ShouldBeEmpty(),
			["en", "fr", "de", "ru", "el", "ja", "ko", "zh"]
		);
	}

	[Fact]
	public void SampleData_HasRealSamples() =>
		Cases.Each(
			(string code, bool ordinal, int atLeast) =>
				PluralSampleChecks.Run(code, ordinal).Checked.ShouldBeGreaterThanOrEqualTo(atLeast),
			[
				("en", false, 20),
				("en", true, 20),
				("fr", false, 20),
				("ru", false, 40),
				("ja", false, 15),
			]
		);
}
