namespace Auxil.Language;

public sealed partial class Russian
{
	/// <summary>
	/// The third-person pronouns: он, она, оно, они. The object is the accusative, which is the same as the genitive
	/// (его, её, их); after a preposition these take н: "у него", "с ней". The possessive (его, её, их) never changes
	/// and is also the possessive alone. The reflexive is "себя". The possessive "свой" is not a slot. There is no
	/// gender-neutral person pronoun, so <see cref="PronounCatalog.Neutral" /> is null.
	/// </summary>
	public PronounCatalog Pronouns { get; } = CreatePronouns();

	private static PronounCatalog CreatePronouns()
	{
		PronounForms they = new("они", "их", "их", "их", "себя", Gender.None, true);
		return new(
			he: new("он", "его", "его", "его", "себя", Gender.Masculine, false),
			she: new("она", "её", "её", "её", "себя", Gender.Feminine, false),
			they: they,
			theyFeminine: they,
			it: new("оно", "его", "его", "его", "себя", Gender.Neuter, false)
		);
	}
}
