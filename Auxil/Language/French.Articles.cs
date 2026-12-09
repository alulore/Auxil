using System.Diagnostics.CodeAnalysis;

namespace Auxil.Language;

/// <summary>French articles and possessives for a <see cref="Noun" />. The game gives the gender; this class does the grammar.</summary>
/// <remarks>
/// Grammar reference: Grevisse, "Le Bon Usage" (articles §§ 579 to 601, élision § 46); Académie française,
/// "L'élision et le h aspiré". Possessives: Grevisse §§ 603 to 606 ("son amie").
/// </remarks>
[SuppressMessage(
	"Performance",
	"CA1822:Mark members as static",
	Justification = "Instance API by design: language objects are used polymorphically via ILanguage and Languages.French."
)]
public sealed partial class French
{
	/// <summary>
	/// The noun with its article: "le loup", "la maison", "l'arbre", "l'homme", "un loup", "une maison", "les loups",
	/// "des chevaux". The article elides to l' before a vowel or a silent h (so "l'amie" for both genders), unless
	/// <see cref="Noun.NoElision" /> is set ("le héros"). The apostrophe is the plain <c>'</c>. A leading y is a
	/// consonant ("le yaourt"). The plural is <see cref="Noun.Plural" />, or when that is null a fallback rule for a
	/// single word: add s; -eau, -au and -eu add x; -al becomes -aux; s, x and z stay. The fallback is wrong for
	/// bleu, pneu, bal, festival, bijou, œil and the like: give those their plural. The plural takes no gender.
	/// </summary>
	/// <param name="noun">The noun. Its gender is needed for the singular.</param>
	/// <param name="definite">True for le, la, l', les; false for un, une, des.</param>
	/// <param name="plural">Whether to use the plural.</param>
	/// <exception cref="ArgumentException">The noun is empty, or a singular noun has no gender or is Neuter.</exception>
	public string WithArticle(Noun noun, bool definite = true, bool plural = false)
	{
		NounGrammar.Require(noun);

		if (plural)
		{
			return $"{(definite ? "les" : "des")} {FrenchSpelling.PluralOf(noun)}";
		}

		bool masculine = NounGrammar.RequireGender(noun, Name, false) == Gender.Masculine;

		return definite
			? FrenchSpelling.Elides(noun)
				? $"l'{noun.Text}"
				: $"{(masculine ? "le" : "la")} {noun.Text}"
			: $"{(masculine ? "un" : "une")} {noun.Text}";
	}

	/// <summary>
	/// The noun with the possessive of its owner, in the third person: "son loup", "sa maison", "ses loups", "leur
	/// maison", "leurs loups". Only the possessed noun and the number of the owner matter, not the gender of the
	/// owner. A feminine singular noun that elides takes son: "son amie". A plural owner (<see cref="PronounForms.IsPlural" />)
	/// takes leur and leurs.
	/// </summary>
	/// <param name="owner">The owner, such as <c>Pronouns.She</c>.</param>
	/// <param name="owned">The possessed noun. Its gender is needed for the singular.</param>
	/// <param name="plural">Whether to use the plural of the possessed noun.</param>
	/// <exception cref="ArgumentException">The noun is empty, or a singular noun has no gender or is Neuter.</exception>
	public string Possessive(PronounForms owner, Noun owned, bool plural = false)
	{
		ArgumentNullException.ThrowIfNull(owner);
		NounGrammar.Require(owned);

		string text = plural ? FrenchSpelling.PluralOf(owned) : owned.Text;
		string determiner =
			owner.IsPlural ? (plural ? "leurs" : "leur")
			: plural ? "ses"
			: SingularDeterminer(owned);

		return $"{determiner} {text}";
	}

	private string SingularDeterminer(Noun owned) =>
		NounGrammar.RequireGender(owned, Name, false) == Gender.Masculine
		|| FrenchSpelling.Elides(owned)
			? "son"
			: "sa";
}
