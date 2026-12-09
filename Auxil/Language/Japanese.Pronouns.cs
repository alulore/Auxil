namespace Auxil.Language;

public sealed partial class Japanese
{
	/// <summary>
	/// The third-person pronouns: 彼, 彼女, 彼ら, 彼女たち, and それ for a thing. The forms are bare, without particles
	/// (use "を", "は" yourself). The possessive is the form with の ("彼の"), the possessive alone adds もの ("彼のもの"),
	/// and the reflexive is the pronoun with 自身 ("彼自身"). それ is a demonstrative ("that"), which Japanese uses for a
	/// thing; its possessive is "その" and it has no possessive alone. Japanese often drops the pronoun and uses the name
	/// instead. There is no established gender-neutral pronoun, so <see cref="PronounCatalog.Neutral" /> is null.
	/// </summary>
	public PronounCatalog Pronouns { get; } =
		new(
			he: new("彼", "彼", "彼の", "彼のもの", "彼自身", Gender.Masculine, false),
			she: new("彼女", "彼女", "彼女の", "彼女のもの", "彼女自身", Gender.Feminine, false),
			they: new("彼ら", "彼ら", "彼らの", "彼らのもの", "彼ら自身", Gender.Masculine, true),
			theyFeminine: new(
				"彼女たち",
				"彼女たち",
				"彼女たちの",
				"彼女たちのもの",
				"彼女たち自身",
				Gender.Feminine,
				true
			),
			it: new("それ", "それ", "その", null, "それ自体", Gender.Neuter, false)
		);
}
