namespace Auxil.Language;

/// <summary>French spelling rules for nouns: when an article elides and how a plural is written without a given one.</summary>
internal static class FrenchSpelling
{
	private const string ELIDING_FIRST_LETTERS = "aeiouhàâäéèêëîïôöùûüœæ";

	/// <summary>
	/// Whether an article or possessive elides before the noun: it starts with a vowel or a silent h and does not
	/// have <see cref="Noun.NoElision" />. A leading y counts as a consonant ("le yaourt", "le yoga").
	/// </summary>
	public static bool Elides(Noun noun) =>
		!noun.NoElision
		&& ELIDING_FIRST_LETTERS.Contains(
			char.ToLowerInvariant(noun.Text[0]),
			StringComparison.Ordinal
		);

	/// <summary>The plural: <see cref="Noun.Plural" /> when given, otherwise the fallback rule of <see cref="Fallback" />.</summary>
	public static string PluralOf(Noun noun) => noun.Plural ?? Fallback(noun.Text);

	/// <summary>
	/// The regular plural of a single word: a word ending in s, x or z stays; -eau, -au and -eu take x; -al becomes
	/// -aux; anything else takes s. Exceptions (bleu, pneu, bal, festival, bijou, œil) need <see cref="Noun.Plural" />.
	/// </summary>
	public static string Fallback(string singular) =>
		singular switch
		{
			[.., 's' or 'x' or 'z'] => singular,
			[.., 'a', 'u'] or [.., 'e', 'u'] => singular + "x",
			[.., 'a', 'l'] => singular[..^1] + "ux",
			_ => singular + "s",
		};
}
