namespace Auxil.Language;

/// <summary>The forms of one English pronoun, and the verb forms that agree with it. Get one from <see cref="English.Pronouns" />.</summary>
/// <param name="Subject">The subject form: "she", "they".</param>
/// <param name="Object">The object form: "her", "them".</param>
/// <param name="Possessive">The possessive before a noun: "her", "their".</param>
/// <param name="PossessiveAlone">The possessive without a noun: "hers", "theirs".</param>
/// <param name="Reflexive">The reflexive form: "herself", "themselves".</param>
/// <param name="IsPlural">Whether the pronoun takes plural verbs ("they", "we", "you").</param>
/// <param name="Is">The present of "to be": "is", "are" or "am".</param>
/// <param name="Was">The past of "to be": "was" or "were".</param>
/// <param name="Has">The present of "to have": "has" or "have".</param>
[PublicAPI]
public sealed record PronounSet(
	string Subject,
	string Object,
	string Possessive,
	string PossessiveAlone,
	string Reflexive,
	bool IsPlural,
	string Is,
	string Was,
	string Has
);
