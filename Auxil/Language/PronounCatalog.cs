namespace Auxil.Language;

/// <summary>
/// The third-person pronoun sets of a language other than English. Get it from the <c>Pronouns</c> property of the
/// language, such as <c>Languages.German.Pronouns.She</c>. Make a set of your own with
/// <c>new PronounForms(...)</c>.
/// </summary>
[PublicAPI]
public sealed class PronounCatalog
{
	internal PronounCatalog(
		PronounForms he,
		PronounForms she,
		PronounForms they,
		PronounForms theyFeminine,
		PronounForms? it = null,
		PronounForms? neutral = null
	)
	{
		He = he;
		She = she;
		They = they;
		TheyFeminine = theyFeminine;
		It = it;
		Neutral = neutral;
	}

	/// <summary>The masculine singular: il, er, он, αυτός, 彼, 그, 他.</summary>
	public PronounForms He { get; }

	/// <summary>The feminine singular: elle, sie, она, αυτή, 彼女, 그녀, 她.</summary>
	public PronounForms She { get; }

	/// <summary>
	/// The plural, for a group of any or mixed gender: ils, sie, они, αυτοί, 彼ら, 그들, 他们. In Greek and French
	/// it is the masculine plural, which is also the mixed one.
	/// </summary>
	public PronounForms They { get; }

	/// <summary>
	/// The plural for an all-feminine group: elles, αυτές, 彼女たち, 그녀들, 她们. The same set as <see cref="They" />
	/// in German and Russian, which do not distinguish.
	/// </summary>
	public PronounForms TheyFeminine { get; }

	/// <summary>
	/// The neuter singular for a thing: es, оно, αυτό, それ, 그것, 它. Null in French, which has no neuter: use
	/// <see cref="He" /> or <see cref="She" /> to match the gender of the noun.
	/// </summary>
	public PronounForms? It { get; }

	/// <summary>
	/// A gender-neutral singular for a person, where one is established. Only French has one: iel. Null in the
	/// other languages.
	/// </summary>
	public PronounForms? Neutral { get; }
}
