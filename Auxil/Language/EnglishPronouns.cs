using System.Diagnostics.CodeAnalysis;

namespace Auxil.Language;

/// <summary>The English pronoun sets. Get it from <see cref="English.Pronouns" />.</summary>
[PublicAPI]
public sealed class EnglishPronouns
{
	internal EnglishPronouns() { }

	/// <summary>he, him, his, his, himself.</summary>
	public PronounSet He { get; } =
		new("he", "him", "his", "his", "himself", false, "is", "was", "has");

	/// <summary>she, her, her, hers, herself.</summary>
	public PronounSet She { get; } =
		new("she", "her", "her", "hers", "herself", false, "is", "was", "has");

	/// <summary>
	/// they, them, their, theirs, themselves. It takes plural verbs ("they are"), singular use included. A game that
	/// wants "themself" for one person can use <see cref="Custom" />.
	/// </summary>
	public PronounSet They { get; } =
		new("they", "them", "their", "theirs", "themselves", true, "are", "were", "have");

	/// <summary>it, it, its, its, itself.</summary>
	public PronounSet It { get; } =
		new("it", "it", "its", "its", "itself", false, "is", "was", "has");

	/// <summary>I, me, my, mine, myself. "I" is always written with a capital letter.</summary>
	public PronounSet I { get; } =
		new("I", "me", "my", "mine", "myself", false, "am", "was", "have");

	/// <summary>you, you, your, yours, yourself. It takes plural verbs ("you are").</summary>
	public PronounSet You { get; } =
		new("you", "you", "your", "yours", "yourself", true, "are", "were", "have");

	/// <summary>we, us, our, ours, ourselves.</summary>
	public PronounSet We { get; } =
		new("we", "us", "our", "ours", "ourselves", true, "are", "were", "have");

	/// <summary>
	/// A pronoun set of your own, such as "xe, xem, xyr, xyrs, xemself". It agrees like "he" (is, was, has) or, with
	/// <paramref name="plural" />, like "they" (are, were, have).
	/// </summary>
	/// <param name="subject">The subject form.</param>
	/// <param name="object">The object form.</param>
	/// <param name="possessive">The possessive before a noun.</param>
	/// <param name="possessiveAlone">The possessive without a noun.</param>
	/// <param name="reflexive">The reflexive form.</param>
	/// <param name="plural">Whether the pronoun takes plural verbs.</param>
	/// <exception cref="ArgumentException">A form is empty or white space.</exception>
	[SuppressMessage(
		"Performance",
		"CA1822:Mark members as static",
		Justification = "Pronouns.Custom sits next to the built-in sets on the instance, as the API is agreed."
	)]
	public PronounSet Custom(
		string subject,
		string @object,
		string possessive,
		string possessiveAlone,
		string reflexive,
		bool plural = false
	) =>
		new(
			EnglishText.Require(subject, nameof(subject)),
			EnglishText.Require(@object, nameof(@object)),
			EnglishText.Require(possessive, nameof(possessive)),
			EnglishText.Require(possessiveAlone, nameof(possessiveAlone)),
			EnglishText.Require(reflexive, nameof(reflexive)),
			plural,
			plural ? "are" : "is",
			plural ? "were" : "was",
			plural ? "have" : "has"
		);
}
