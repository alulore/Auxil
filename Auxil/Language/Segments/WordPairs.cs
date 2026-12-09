using Auxil.Language.Generated;

namespace Auxil.Language.Segments;

/// <summary>
/// The word break rules WB5 to WB16 of UAX #29 as a table over the class of the previous and the next character.
/// </summary>
/// <remarks>
/// Rules WB5 to WB16 of Unicode Standard Annex #29
/// (<see href="https://www.unicode.org/reports/tr29/#Word_Boundary_Rules" />), written from the specification text.
/// </remarks>
internal static class WordPairs
{
	private const int WIDTH = 32;

	private static readonly WordJoin[] Table = Build();

	/// <summary>What the rules say about a pair of classes.</summary>
	/// <param name="previous">The class of the character before the position (WB4 already applied).</param>
	/// <param name="next">The class of the character after the position.</param>
	internal static WordJoin Of(WordBreakClass previous, WordBreakClass next) =>
		Table[((int)previous * WIDTH) + (int)next];

	private static WordJoin[] Build()
	{
		WordBreakClass[] letters = [WordBreakClass.ALetter, WordBreakClass.HebrewLetter];
		WordBreakClass[] midLetters =
		[
			WordBreakClass.MidLetter,
			WordBreakClass.MidNumLet,
			WordBreakClass.SingleQuote,
		];
		WordBreakClass[] midNumbers =
		[
			WordBreakClass.MidNum,
			WordBreakClass.MidNumLet,
			WordBreakClass.SingleQuote,
		];
		WordBreakClass[] number = [WordBreakClass.Numeric];
		WordBreakClass[] hebrew = [WordBreakClass.HebrewLetter];
		WordBreakClass[] katakana = [WordBreakClass.Katakana];
		WordBreakClass[] extend = [WordBreakClass.ExtendNumLet];
		WordBreakClass[] wordParts = [.. letters, .. number, .. katakana];
		WordJoin[] table = new WordJoin[WIDTH * WIDTH];

		Set(table, letters, letters, WordJoin.Always);
		Set(table, letters, midLetters, WordJoin.IfLetterFollows);
		Set(table, midLetters, letters, WordJoin.IfLetterPrecedes);
		Set(table, hebrew, [WordBreakClass.SingleQuote], WordJoin.Always);
		Set(table, hebrew, [WordBreakClass.DoubleQuote], WordJoin.IfHebrewFollows);
		Set(table, [WordBreakClass.DoubleQuote], hebrew, WordJoin.IfHebrewPrecedes);
		Set(table, number, number, WordJoin.Always);
		Set(table, letters, number, WordJoin.Always);
		Set(table, number, letters, WordJoin.Always);
		Set(table, midNumbers, number, WordJoin.IfNumberPrecedes);
		Set(table, number, midNumbers, WordJoin.IfNumberFollows);
		Set(table, katakana, katakana, WordJoin.Always);
		Set(table, [.. wordParts, .. extend], extend, WordJoin.Always);
		Set(table, extend, wordParts, WordJoin.Always);
		Set(
			table,
			[WordBreakClass.RegionalIndicator],
			[WordBreakClass.RegionalIndicator],
			WordJoin.RegionalPair
		);

		return table;
	}

	private static void Set(
		WordJoin[] table,
		WordBreakClass[] previous,
		WordBreakClass[] next,
		WordJoin join
	)
	{
		foreach (WordBreakClass left in previous)
		{
			foreach (WordBreakClass right in next)
			{
				table[((int)left * WIDTH) + (int)right] = join;
			}
		}
	}
}
