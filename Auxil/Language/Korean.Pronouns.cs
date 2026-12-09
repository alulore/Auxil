namespace Auxil.Language;

public sealed partial class Korean
{
	/// <summary>
	/// The third-person pronouns: 그, 그녀, 그들, 그녀들, and 그것 for a thing. The forms are bare, without particles:
	/// attach them with <see cref="Topic" /> and the others ("그녀는"). The possessive adds 의 ("그의"), the possessive
	/// alone adds 의 것 ("그의 것"), and the reflexive adds 자신 ("그 자신"). 그 and 그녀 are mostly written Korean;
	/// speech usually uses the name or 그 사람. There is no established gender-neutral pronoun, so
	/// <see cref="PronounCatalog.Neutral" /> is null.
	/// </summary>
	public PronounCatalog Pronouns { get; } =
		new(
			he: new("그", "그", "그의", "그의 것", "그 자신", Gender.Masculine, false),
			she: new("그녀", "그녀", "그녀의", "그녀의 것", "그녀 자신", Gender.Feminine, false),
			they: new("그들", "그들", "그들의", "그들의 것", "그들 자신", Gender.Masculine, true),
			theyFeminine: new(
				"그녀들",
				"그녀들",
				"그녀들의",
				"그녀들의 것",
				"그녀들 자신",
				Gender.Feminine,
				true
			),
			it: new("그것", "그것", "그것의", null, "그것 자체", Gender.Neuter, false)
		);
}
