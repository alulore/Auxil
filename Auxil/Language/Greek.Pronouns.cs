namespace Auxil.Language;

public sealed partial class Greek
{
	/// <summary>
	/// The third-person pronouns: αυτός, αυτή, αυτό, αυτοί, αυτές. The subject and the object are the strong forms
	/// (the object is the accusative "αυτόν"); the weak object clitics (τον, την, το) are not covered. The possessive
	/// is the weak genitive (του, της, τους), which follows its noun: "το σπίτι του". The possessive alone is
	/// "δικός του", an adjective that changes with the noun, so it is null. The reflexive is the accusative phrase
	/// "τον εαυτό του" (εαυτός is a masculine noun used for every gender, so only the possessive changes). They is the masculine plural, which is also the mixed one.
	/// </summary>
	public PronounCatalog Pronouns { get; } =
		new(
			he: new("αυτός", "αυτόν", "του", null, "τον εαυτό του", Gender.Masculine, false),
			she: new("αυτή", "αυτήν", "της", null, "τον εαυτό της", Gender.Feminine, false),
			they: new("αυτοί", "αυτούς", "τους", null, "τους εαυτούς τους", Gender.Masculine, true),
			theyFeminine: new(
				"αυτές",
				"αυτές",
				"τους",
				null,
				"τους εαυτούς τους",
				Gender.Feminine,
				true
			),
			it: new("αυτό", "αυτό", "του", null, "τον εαυτό του", Gender.Neuter, false)
		);
}
