namespace Auxil.Language;

public sealed partial class German
{
	/// <summary>
	/// The third-person pronouns: er, sie, es, and sie for the plural. The subject is the nominative and the object
	/// is the accusative ("ihn"); the dative ("ihm", "ihr", "ihnen") is not covered. The reflexive is "sich". The
	/// possessive is null, because it depends on the possessed noun: use <see cref="Possessive" />. German has no
	/// established gender-neutral person pronoun, so <see cref="PronounCatalog.Neutral" /> is null.
	/// </summary>
	public PronounCatalog Pronouns { get; } = CreatePronouns();

	private static PronounCatalog CreatePronouns()
	{
		PronounForms they = new("sie", "sie", null, null, "sich", Gender.None, true);
		return new(
			he: new("er", "ihn", null, null, "sich", Gender.Masculine, false),
			she: new("sie", "sie", null, null, "sich", Gender.Feminine, false),
			they: they,
			theyFeminine: they,
			it: new("es", "es", null, null, "sich", Gender.Neuter, false)
		);
	}
}
