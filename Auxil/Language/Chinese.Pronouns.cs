namespace Auxil.Language;

public sealed partial class Chinese
{
	/// <summary>
	/// The third-person pronouns in simplified characters: 他, 她, 它, 他们, 她们. The forms are bare. The possessive
	/// adds 的 ("他的") and is also the possessive alone; the reflexive adds 自己 ("他自己"). All of them are
	/// pronounced the same (tā), and 他 is also used for a person of unknown gender. Chinese has no established
	/// gender-neutral pronoun in writing, so <see cref="PronounCatalog.Neutral" /> is null.
	/// </summary>
	public PronounCatalog Pronouns { get; } =
		new(
			he: new("他", "他", "他的", "他的", "他自己", Gender.Masculine, false),
			she: new("她", "她", "她的", "她的", "她自己", Gender.Feminine, false),
			they: new("他们", "他们", "他们的", "他们的", "他们自己", Gender.Masculine, true),
			theyFeminine: new(
				"她们",
				"她们",
				"她们的",
				"她们的",
				"她们自己",
				Gender.Feminine,
				true
			),
			it: new("它", "它", "它的", "它的", "它自己", Gender.Neuter, false)
		);
}
