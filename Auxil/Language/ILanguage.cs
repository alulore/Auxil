using System.Globalization;

namespace Auxil.Language;

/// <summary>
/// What every supported language can do: plural categories, lists, number spelling and
/// capitalization, all from CLDR data. Implementations are immutable and thread-safe.
/// </summary>
[PublicAPI]
public interface ILanguage
{
	/// <summary>The language code, such as <c>"en"</c>.</summary>
	string Code { get; }

	/// <summary>The English name of the language, such as <c>"English"</c>.</summary>
	string Name { get; }

	/// <summary>The culture used for casing. The current culture is never used.</summary>
	CultureInfo Culture { get; }

	/// <summary>The public CLDR number rule sets of the language, such as <c>"spellout-cardinal-feminine"</c>.</summary>
	IReadOnlyList<string> NumberRuleSets { get; }

	/// <summary>
	/// The CLDR cardinal plural category of a count, as it is written. A decimal keeps its trailing
	/// zeros, and they change the category: <c>1m</c> is One in English and <c>1.0m</c> is Other.
	/// Negative counts use their absolute value.
	/// </summary>
	/// <param name="count">The count.</param>
	PluralCategory PluralOf(decimal count);

	/// <summary>The CLDR cardinal plural category of a whole count. Negative counts use their absolute value.</summary>
	/// <param name="count">The count.</param>
	PluralCategory PluralOf(long count);

	/// <summary>The CLDR ordinal plural category of a number, such as Few for 3 in English.</summary>
	/// <param name="number">The number. Negative numbers use their absolute value.</param>
	PluralCategory OrdinalPluralOf(long number);

	/// <summary>Joins items as a list with the language's own words and punctuation.</summary>
	/// <param name="items">The items. An empty list gives an empty string and one item is returned as it is.</param>
	/// <param name="style">How the last items are joined.</param>
	string JoinList(IReadOnlyList<string> items, ListStyle style = ListStyle.And);

	/// <summary>Spells a number with the default rule set (<c>spellout-numbering</c>): 21 is "twenty-one".</summary>
	/// <param name="number">The number.</param>
	string NumberInWords(long number);

	/// <summary>Spells a number with a named rule set, such as <c>"spellout-cardinal-feminine"</c>.</summary>
	/// <param name="number">The number.</param>
	/// <param name="ruleSet">One of <see cref="NumberRuleSets" />.</param>
	/// <exception cref="NotSupportedException">The language has no such rule set.</exception>
	string NumberInWords(long number, string ruleSet);

	/// <summary>
	/// Spells an ordinal: 21 is "twenty-first". It uses <c>spellout-ordinal</c>; where a language only has gendered
	/// ordinals it uses the first that exists of <c>spellout-ordinal-masculine</c>, <c>spellout-ordinal-neuter</c>,
	/// then the first public <c>spellout-ordinal-*</c> rule set alphabetically (Korean: <c>spellout-ordinal-native</c>).
	/// Other sets are reachable with <see cref="NumberInWords(long, string)" />.
	/// </summary>
	/// <param name="number">The number.</param>
	string OrdinalInWords(long number);

	/// <summary>
	/// Writes an ordinal in digits: 21 is "21st". It uses the CLDR <c>digits-ordinal-masculine</c>, then
	/// <c>digits-ordinal-neuter</c>, then the first <c>digits-ordinal-*</c> set alphabetically when the language has
	/// gendered sets (Russian: "21-й"), otherwise <c>digits-ordinal</c>. CLDR has no usable data for two languages,
	/// so they are written by hand: German "21." and Greek "21ος".
	/// </summary>
	/// <param name="number">The number.</param>
	string OrdinalNumber(long number);

	/// <summary>Title-cases the first grapheme of the text with this language's culture and keeps the rest.</summary>
	/// <param name="text">The text.</param>
	string Capitalize(string text);
}
