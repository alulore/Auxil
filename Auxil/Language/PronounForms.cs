namespace Auxil.Language;

/// <summary>
/// The forms of one third-person pronoun in a language other than English (English has <see cref="PronounSet" />,
/// which also holds verb forms). Slots a language does not have as one fixed word are null. Get sets from the
/// <c>Pronouns</c> property of the language, such as <c>Languages.Russian.Pronouns.She</c>.
/// </summary>
/// <param name="Subject">The subject form: "il", "er", "она", "他".</param>
/// <param name="Object">The object form, as the language's page says: usually the accusative or the form after a preposition.</param>
/// <param name="Possessive">
/// The possessive that does not change with the possessed noun: Russian "её", Chinese "她的". Null in French and
/// German, where it depends on the possessed noun (use their <c>Possessive</c> method).
/// </param>
/// <param name="PossessiveAlone">
/// The possessive standing alone ("hers"), when it is one fixed word: Russian "её", Chinese "她的". Null where it
/// inflects or is a phrase.
/// </param>
/// <param name="Reflexive">The reflexive form: French "se", German "sich", Russian "себя", Chinese "她自己".</param>
/// <param name="Gender">
/// The grammatical gender of the pronoun. German uses it to choose sein or ihr. None for a set that has no gender.
/// </param>
/// <param name="IsPlural">Whether the pronoun is plural: "ils", "sie" (they), "они", "他们". French and German use it for the possessive.</param>
[PublicAPI]
public sealed record PronounForms(
	string Subject,
	string Object,
	string? Possessive,
	string? PossessiveAlone,
	string Reflexive,
	Gender Gender,
	bool IsPlural
);
