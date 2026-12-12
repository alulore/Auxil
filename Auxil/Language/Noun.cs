namespace Auxil.Language;

/// <summary>
/// A noun and the facts about it that a grammar rule cannot work out from the spelling. The caller supplies the
/// facts and the language applies the grammar; Auxil keeps no noun dictionary.
/// </summary>
/// <param name="Text">The singular noun as written: "livre", "Buch", "猫".</param>
/// <param name="Gender">
/// The grammatical gender. Used by <see cref="French" /> and <see cref="German" /> for articles and possessives.
/// </param>
/// <param name="Plural">
/// The plural. Used by <see cref="French" /> (when null, a simple fallback rule is used) and
/// <see cref="German" /> (required for any plural).
/// </param>
/// <param name="Counter">
/// The counter word (classifier) of the noun: 匹 for a cat in Japanese, 只 in Chinese. Used by
/// <see cref="Japanese" /> and <see cref="Chinese" />; when null, a default counter is used.
/// </param>
/// <param name="NoElision">
/// Used by <see cref="French" />: the noun starts with a vowel sound or a silent h but does not elide, such as
/// "héros" or "haricot" (aspirated h), so it is "le héros", not "l'héros".
/// </param>
[PublicAPI]
public sealed record Noun(
	string Text,
	Gender Gender = Gender.None,
	string? Plural = null,
	string? Counter = null,
	bool NoElision = false
);
