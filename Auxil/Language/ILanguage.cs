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

	/// <summary>
	/// The form of a noun for a count, by the language's cardinal plural category (see <see cref="PluralOf(long)" />).
	/// A category the forms do not set uses <see cref="PluralForms.Other" />. Russian: 1 "волк", 2 "волка", 5 "волков".
	/// The number itself is not written.
	/// </summary>
	/// <param name="count">The count. Negative counts use their absolute value.</param>
	/// <param name="forms">The forms of the noun.</param>
	string ByCount(long count, PluralForms forms);

	/// <summary>
	/// The form of a noun for a decimal count, by <see cref="PluralOf(decimal)" />: in Russian 1.5 is Other, so it
	/// takes the form of "волка".
	/// </summary>
	/// <param name="count">The count, with its trailing zeros as written.</param>
	/// <param name="forms">The forms of the noun.</param>
	string ByCount(decimal count, PluralForms forms);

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

	/// <summary>
	/// The words of a text, in order and as typed. A word is a UAX #29 word segment that holds a letter, a number
	/// or an ideograph, so punctuation and spaces are dropped. Tailoring: letters on both sides of a hyphen
	/// (U+002D, U+2010, U+2011) make one word ("well-known"); apostrophes inside a word stay ("don't", "it's",
	/// "o'clock", also U+2019); apostrophes and quotes around a word are not part of it ("‘curly’" is "curly").
	/// Chinese and Japanese have no spaces: the default rules give one word per ideograph and per hiragana letter,
	/// and one word per katakana run, a character-level fallback until a dictionary is added.
	/// </summary>
	/// <param name="text">The text.</param>
	IReadOnlyList<string> Words(string text);

	/// <summary>The same words as <see cref="Words" />, as ranges of the text, without allocating.</summary>
	/// <param name="text">The text. The ranges are only valid for this text.</param>
	WordRangeEnumerator WordRanges(ReadOnlySpan<char> text);

	/// <summary>
	/// The sentences of a text, trimmed, by UAX #29 with the language's CLDR abbreviations: a break right after
	/// "Mr.", "Dr.", "e.g." or "z.B." is suppressed. A line break always ends a sentence, so a line without final
	/// punctuation is a sentence of its own. A period followed by a lower case letter does not end a sentence.
	/// </summary>
	/// <param name="text">The text.</param>
	IReadOnlyList<string> Sentences(string text);

	/// <summary>The same sentences as <see cref="Sentences" />, as ranges of the text, without allocating.</summary>
	/// <param name="text">The text. The ranges are only valid for this text.</param>
	SentenceRangeEnumerator SentenceRanges(ReadOnlySpan<char> text);

	/// <summary>The number of words, see <see cref="Words" />.</summary>
	/// <param name="text">The text.</param>
	int CountWords(string text);

	/// <summary>The number of sentences, see <see cref="Sentences" />.</summary>
	/// <param name="text">The text.</param>
	int CountSentences(string text);

	/// <summary>
	/// The number of different words, ignoring case with this language's culture. A right single quotation mark
	/// (U+2019) is the same as an apostrophe.
	/// </summary>
	/// <param name="text">The text.</param>
	int CountUniqueWords(string text);

	/// <summary>
	/// How often each word occurs. Keys are the words lower-cased with this language's culture and a plain
	/// apostrophe. Apostrophes inside a word stay ("don't"); apostrophes and quotes around a word are not part of
	/// it, so "'tis" counts as "tis" and "Jones'" as "jones".
	/// </summary>
	/// <param name="text">The text.</param>
	IReadOnlyDictionary<string, int> WordFrequency(string text);

	/// <summary>
	/// Capitalizes the first letter of every sentence, skipping leading quotes, brackets and spaces:
	/// <c>"hi," she said. "yes."</c> becomes <c>"Hi," she said. "Yes."</c>. Sentences come from
	/// <see cref="Sentences" /> (so "Mr. smith" stays), except that lower case after a period and a space starts
	/// a sentence here ("it works. yes"). Each line starts a sentence. The first grapheme is title-cased with the
	/// language's culture. Japanese, Korean and Chinese have no case and return the text unchanged.
	/// </summary>
	/// <param name="text">The text.</param>
	string CapitalizeSentences(string text);

	/// <summary>
	/// Shortens text to at most <paramref name="maxLength" /> graphemes, ellipsis included. Text that fits is
	/// returned unchanged. Otherwise it is cut at the last word boundary that fits, trailing spaces and
	/// punctuation are dropped and the ellipsis is added. If the first word alone does not fit it is cut at a
	/// grapheme boundary. A grapheme, emoji or combining mark is never split. Japanese and Chinese cut at any
	/// grapheme, because their words are single characters.
	/// </summary>
	/// <param name="text">The text.</param>
	/// <param name="maxLength">The most graphemes in the result.</param>
	/// <param name="ellipsis">The text that marks the cut.</param>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="maxLength" /> is less than the length of the ellipsis.</exception>
	string Shorten(string text, int maxLength, string ellipsis = "…");

	/// <summary>
	/// The words that carry the meaning of a text: lower-cased with this language's culture, without stop words and
	/// stemmed. English removes about 175 common function words and uses the Snowball "Porter2" stemmer; the other
	/// languages have no stop list and no stemmer yet, so they only lower-case.
	/// </summary>
	/// <param name="text">The text.</param>
	IReadOnlyList<string> ContentWords(string text);

	/// <summary>
	/// How alike two texts are, from 0 to 1: half the Jaccard index of their <see cref="ContentWords" /> sets plus
	/// half the longest common subsequence of the two word sequences divided by the longer one. Two texts without
	/// content words give 1; one text without content words and one with give 0.
	/// </summary>
	/// <param name="first">The first text.</param>
	/// <param name="second">The second text.</param>
	double Similarity(string first, string second);
}
