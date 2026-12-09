namespace Auxil.Language;

public sealed partial class French
{
	/// <summary>
	/// The third-person pronouns: il, elle, ils, elles, and the gender-neutral iel. The object is the stressed form
	/// used after a preposition ("avec lui", "pour elle"), and the reflexive is the clitic "se". The possessive is
	/// null, because it depends on the possessed noun: use <see cref="Possessive" />. French has no neuter, so
	/// <see cref="PronounCatalog.It" /> is null. iel (object "ellui") is a recent coinage: Le Robert added it in 2021,
	/// and the Académie française does not accept it.
	/// </summary>
	public PronounCatalog Pronouns { get; } =
		new(
			he: new("il", "lui", null, null, "se", Gender.Masculine, false),
			she: new("elle", "elle", null, null, "se", Gender.Feminine, false),
			they: new("ils", "eux", null, null, "se", Gender.Masculine, true),
			theyFeminine: new("elles", "elles", null, null, "se", Gender.Feminine, true),
			neutral: new("iel", "ellui", null, null, "se", Gender.None, false)
		);
}
