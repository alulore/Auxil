using ILanguage = Auxil.Language.ILanguage;

namespace Auxil.Tests.Language;

/// <summary>Spells extreme numbers with every public rule set of a language.</summary>
internal static class RuleSetSweep
{
	private static readonly long[] Numbers =
	[
		0,
		1,
		-1,
		21,
		1000,
		1_000_000_000_000_000_000,
		long.MaxValue,
		long.MinValue,
	];

	public static List<string> Failures(ILanguage language)
	{
		List<string> failures = [];

		foreach (string ruleSet in language.NumberRuleSets)
		{
			foreach (long number in Numbers)
			{
				string? failure = Failure(language, ruleSet, number);

				if (failure is not null)
				{
					failures.Add(failure);
				}
			}
		}

		return failures;
	}

	private static string? Failure(ILanguage language, string ruleSet, long number)
	{
		try
		{
			string words = language.NumberInWords(number, ruleSet);
			return words.Length == 0 ? $"{language.Code} {ruleSet} {number}: empty" : null;
		}
		catch (Exception exception)
		{
			return $"{language.Code} {ruleSet} {number}: {exception.GetType().Name} {exception.Message}";
		}
	}
}
