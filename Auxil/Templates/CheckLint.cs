namespace Auxil.Templates;

internal static class CheckLint
{
	private static readonly (string Pattern, string Message)[] Spacing =
	[
		(" ,", "a space before a comma"),
		(",,", "a double comma"),
		(", .", "a comma before a full stop"),
	];

	internal static IEnumerable<(string Code, string Message)> Lint(
		string output,
		HashSet<char> literalChars
	)
	{
		if (string.IsNullOrWhiteSpace(output))
		{
			yield return ("C001", "the template renders empty");

			yield break;
		}

		foreach (
			char bracket in "{}[]".Where(c =>
				output.Contains(c, StringComparison.Ordinal) && !literalChars.Contains(c)
			)
		)
		{
			yield return ("C002", $"the output has a leftover {bracket}");
		}

		if (output.Contains("  ", StringComparison.Ordinal))
		{
			yield return ("C003", "the output has a double space");
		}

		foreach (
			(string pattern, string message) in Spacing.Where(item =>
				output.Contains(item.Pattern, StringComparison.Ordinal)
			)
		)
		{
			yield return ("C004", $"the output has {message}");
		}

		if (char.IsLower(output[0]))
		{
			yield return ("C005", "the output starts with a lowercase letter");
		}

		foreach (string word in RepeatedWords(output))
		{
			yield return ("C006", $"the word \"{word}\" is repeated");
		}
	}

	private static IEnumerable<string> RepeatedWords(string output)
	{
		string[] words = output.Split(' ', StringSplitOptions.RemoveEmptyEntries);

		return words
			.Zip(words.Skip(1))
			.Where(pair =>
				pair.First.All(char.IsLetter)
				&& string.Equals(pair.First, pair.Second, StringComparison.OrdinalIgnoreCase)
			)
			.Select(pair => pair.First.ToLowerInvariant())
			.Distinct();
	}
}
