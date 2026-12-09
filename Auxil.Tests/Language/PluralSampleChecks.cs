using System.Globalization;
using Auxil.Language;
using Auxil.Tests.Language.Generated;
using ILanguage = Auxil.Language.ILanguage;

namespace Auxil.Tests.Language;

/// <summary>Runs the generated CLDR plural samples against a language.</summary>
internal static class PluralSampleChecks
{
	public static PluralSampleReport Run(string code, bool ordinal)
	{
		ILanguage language = Languages.Get(code);
		List<string> mismatches = [];
		int checks = 0;

		foreach (PluralSampleSet set in Sets(code, ordinal))
		{
			foreach (string sample in set.Integers)
			{
				checks++;
				Check(
					mismatches,
					set,
					sample,
					Of(language, ordinal, long.Parse(sample, CultureInfo.InvariantCulture))
				);
				checks++;
				Check(mismatches, set, sample, OfDecimal(language, ordinal, sample));
			}

			foreach (string sample in set.Decimals)
			{
				checks++;
				Check(mismatches, set, sample, OfDecimal(language, ordinal, sample));
			}
		}

		return new PluralSampleReport(checks, mismatches);
	}

	private static IEnumerable<PluralSampleSet> Sets(string code, bool ordinal) =>
		PluralSampleData.All.Where(set => set.Language == code && set.Ordinal == ordinal);

	private static PluralCategory Of(ILanguage language, bool ordinal, long number) =>
		ordinal ? language.OrdinalPluralOf(number) : language.PluralOf(number);

	private static PluralCategory? OfDecimal(ILanguage language, bool ordinal, string sample) =>
		ordinal ? null : language.PluralOf(decimal.Parse(sample, CultureInfo.InvariantCulture));

	private static void Check(
		List<string> mismatches,
		PluralSampleSet set,
		string sample,
		PluralCategory? actual
	)
	{
		string? name = actual?.ToString().ToLowerInvariant();

		if (name is not null && name != set.Category)
		{
			mismatches.Add(
				$"{set.Language} {(set.Ordinal ? "ordinal" : "cardinal")} {sample}: expected {set.Category}, got {name}"
			);
		}
	}
}
