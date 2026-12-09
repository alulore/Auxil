using System.Diagnostics.CodeAnalysis;

namespace Auxil.Language;

/// <summary>Chinese measure words: a number, the measure word (counter) and the noun.</summary>
/// <remarks>
/// Grammar reference: Li and Thompson, "Mandarin Chinese: A Functional Reference Grammar" (classifiers); 现代汉语词典
/// entries 两 and 量词. The counter of each noun is given by the game in <see cref="Noun.Counter" /> (只 for a cat, 个 for
/// a person).
/// </remarks>
[SuppressMessage(
	"Performance",
	"CA1822:Mark members as static",
	Justification = "Instance API by design: language objects are used polymorphically via ILanguage and Languages.Chinese."
)]
public sealed partial class Chinese
{
	private const string COUNTER_NUMBER_RULE_SET = "spellout-cardinal-alternate2";

	/// <summary>
	/// A count in digits with its counter and noun: "3只猫", "2个人", "1,000只猫". Digits stay digits, so 2 is "2",
	/// not 两. Without <see cref="Noun.Counter" /> the general counter 个 is used.
	/// </summary>
	/// <param name="count">The count, not negative.</param>
	/// <param name="noun">The noun, with its counter.</param>
	/// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
	public string Count(long count, Noun noun)
	{
		NounGrammar.Require(noun);
		return GroupedDigits(NounGrammar.RequireCount(count)) + CounterOf(noun) + noun.Text;
	}

	/// <summary>
	/// A count in words with its counter and noun: "三只猫", "十二只猫", "两只猫". The numerals are the CLDR rule set
	/// <c>spellout-cardinal-alternate2</c>, which writes 两 for a 2 before a counter: 2 is "两", 200 is "两百", 2000 is
	/// "两千", 20000 is "两万", 2200 is "两千两百" and 202 is "两百零二". A 2 before 十 or at the end after 十 stays 二: 12
	/// is "十二", 20 is "二十", 22 is "二十二", 200000 is "二十万". 0 is "零". "二百" is also correct for 200, but 两百 is
	/// the usual form before a counter.
	/// </summary>
	/// <param name="count">The count, not negative.</param>
	/// <param name="noun">The noun, with its counter.</param>
	/// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
	public string CountInWords(long count, Noun noun)
	{
		NounGrammar.Require(noun);
		return NumberInWords(NounGrammar.RequireCount(count), COUNTER_NUMBER_RULE_SET)
			+ CounterOf(noun)
			+ noun.Text;
	}

	private static string CounterOf(Noun noun) =>
		string.IsNullOrWhiteSpace(noun.Counter) ? "个" : noun.Counter;
}
