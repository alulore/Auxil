namespace Auxil.Language;

/// <summary>Checks on a <see cref="Noun" /> shared by the languages that use its gender or plural.</summary>
internal static class NounGrammar
{
	/// <summary>Checks the noun has text.</summary>
	public static void Require(Noun noun) =>
		ArgumentException.ThrowIfNullOrWhiteSpace(noun.Text, nameof(noun));

	/// <summary>Checks the noun has a gender the language uses, and returns it.</summary>
	/// <param name="noun">The noun.</param>
	/// <param name="language">The language name, for the message.</param>
	/// <param name="hasNeuter">Whether the language has a neuter.</param>
	public static Gender RequireGender(Noun noun, string language, bool hasNeuter)
	{
		Require(noun);

		return noun.Gender switch
		{
			Gender.None => throw new ArgumentException(
				$"The {language} noun '{noun.Text}' needs a Gender.",
				nameof(noun)
			),
			Gender.Neuter when !hasNeuter => throw new ArgumentException(
				$"{language} has no neuter gender, but the noun '{noun.Text}' is Neuter.",
				nameof(noun)
			),
			_ => noun.Gender,
		};
	}

	/// <summary>Checks a counted amount is not negative, and returns it.</summary>
	public static long RequireCount(long count) =>
		count >= 0
			? count
			: throw new ArgumentOutOfRangeException(
				nameof(count),
				count,
				"A counted amount cannot be negative."
			);
}
