using System.Diagnostics.CodeAnalysis;

namespace Auxil.Language;

/// <summary>Japanese counters: a number and the counter word of the thing counted.</summary>
/// <remarks>
/// Grammar reference: Makino and Tsutsui, "A Dictionary of Basic Japanese Grammar" (josuushi, "counters"); 国語辞典 entries
/// 助数詞. The counter of each noun is given by the game in <see cref="Noun.Counter" /> (匹 for a cat, 本 for a bottle).
/// </remarks>
[SuppressMessage(
	"Performance",
	"CA1822:Mark members as static",
	Justification = "Instance API by design: language objects are used polymorphically via ILanguage and Languages.Japanese."
)]
public sealed partial class Japanese
{
	/// <summary>
	/// A count in digits with its counter: "3匹". Only the number and the counter are returned, because the noun
	/// usually comes first with its own particle: "猫を3匹". Large numbers use the CLDR group separator ("1,000匹").
	/// Without <see cref="Noun.Counter" /> the native counter つ is used for 1 to 9 ("3つ") and the general counter 個
	/// for anything else ("10個", "0個").
	/// </summary>
	/// <param name="count">The count, not negative.</param>
	/// <param name="noun">The noun, with its counter.</param>
	/// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
	public string Count(long count, Noun noun)
	{
		NounGrammar.Require(noun);
		return GroupedDigits(NounGrammar.RequireCount(count)) + CounterOf(count, noun);
	}

	/// <summary>
	/// A count in kanji numerals with its counter: "三匹", "十二匹", "一万匹". The numerals are the CLDR
	/// <c>spellout-numbering</c> rules ("百" for 100, "〇" for 0). The noun text is not returned, see <see cref="Count" />.
	/// </summary>
	/// <param name="count">The count, not negative.</param>
	/// <param name="noun">The noun, with its counter.</param>
	/// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
	public string CountInWords(long count, Noun noun)
	{
		NounGrammar.Require(noun);
		return NumberInWords(NounGrammar.RequireCount(count)) + CounterOf(count, noun);
	}

	private static string CounterOf(long count, Noun noun) =>
		string.IsNullOrWhiteSpace(noun.Counter)
			? count is >= 1 and <= 9
				? "つ"
				: "個"
			: noun.Counter;
}
