using System.Diagnostics.CodeAnalysis;

namespace Auxil.Language;

/// <summary>German articles and possessives for a <see cref="Noun" />, in the nominative. The game gives the gender and plural; this class does the grammar.</summary>
/// <remarks>
/// Grammar reference: the Duden grammar covers articles and possessive articles. The plural of a German noun cannot be
/// derived reliably, so it is always supplied.
/// </remarks>
[SuppressMessage(
	"Performance",
	"CA1822:Mark members as static",
	Justification = "Instance API by design: language objects are used polymorphically via ILanguage and Languages.German."
)]
public sealed partial class German
{
	/// <summary>
	/// The noun with its article in the nominative: "der Wolf", "die Katze", "das Haus", "ein Wolf", "eine Katze",
	/// "ein Haus", "die Wölfe". The indefinite plural has no article: "Wölfe". The plural needs no gender.
	/// </summary>
	/// <param name="noun">The noun. Its gender is needed for the singular, and its plural for the plural.</param>
	/// <param name="definite">True for der, die, das; false for ein, eine.</param>
	/// <param name="plural">Whether to use the plural.</param>
	/// <exception cref="ArgumentException">
	/// The noun is empty, a singular noun has no gender, or a plural is wanted and <see cref="Noun.Plural" /> is null.
	/// </exception>
	public string WithArticle(Noun noun, bool definite = true, bool plural = false)
	{
		NounGrammar.Require(noun);

		if (plural)
		{
			string forms = PluralText(noun);
			return definite ? $"die {forms}" : forms;
		}

		return NounGrammar.RequireGender(noun, Name, true) switch
		{
			Gender.Masculine => $"{(definite ? "der" : "ein")} {noun.Text}",
			Gender.Feminine => $"{(definite ? "die" : "eine")} {noun.Text}",
			_ => $"{(definite ? "das" : "ein")} {noun.Text}",
		};
	}

	/// <summary>
	/// The noun with the possessive of its owner in the nominative: "sein Wolf", "seine Katze", "ihr Haus", "seine
	/// Wölfe", "ihre Katze". The owner decides the stem: sein for a masculine or neuter singular owner, ihr for a
	/// feminine singular or any plural owner. The possessed noun decides the ending: none for a masculine or neuter
	/// singular, -e for a feminine singular and for every plural. First and second person are not covered.
	/// </summary>
	/// <param name="owner">The owner, such as <c>Pronouns.She</c>. It needs a gender unless it is plural.</param>
	/// <param name="owned">The possessed noun. Its gender is needed for the singular, its plural for the plural.</param>
	/// <param name="plural">Whether to use the plural of the possessed noun.</param>
	/// <exception cref="ArgumentException">
	/// The noun is empty, the owner has no gender, a singular noun has no gender, or a plural is wanted and
	/// <see cref="Noun.Plural" /> is null.
	/// </exception>
	public string Possessive(PronounForms owner, Noun owned, bool plural = false)
	{
		ArgumentNullException.ThrowIfNull(owner);
		NounGrammar.Require(owned);

		string stem = OwnerStem(owner);
		bool ending = plural || NounGrammar.RequireGender(owned, Name, true) == Gender.Feminine;

		return $"{stem}{(ending ? "e" : "")} {(plural ? PluralText(owned) : owned.Text)}";
	}

	private static string OwnerStem(PronounForms owner) =>
		owner.IsPlural
			? "ihr"
			: owner.Gender switch
			{
				Gender.Feminine => "ihr",
				Gender.Masculine or Gender.Neuter => "sein",
				_ => throw new ArgumentException(
					"The owner needs a Gender, or IsPlural.",
					nameof(owner)
				),
			};

	private static string PluralText(Noun noun) =>
		noun.Plural
		?? throw new ArgumentException(
			$"German has no rule for plurals: set Noun.Plural for '{noun.Text}'.",
			nameof(noun)
		);
}
