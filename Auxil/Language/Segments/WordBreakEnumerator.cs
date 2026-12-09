using Auxil.Language.Generated;

namespace Auxil.Language.Segments;

/// <summary>
/// The untailored word boundaries of UAX #29, rules WB1 to WB999, as a range after range walk over UTF-16 text.
/// </summary>
/// <remarks>
/// Implements the rules of Unicode Standard Annex #29, Word Boundaries
/// (<see href="https://www.unicode.org/reports/tr29/#Word_Boundaries" />), written from the specification text.
/// WB4 (ignore Extend, Format and ZWJ after a character) is applied by keeping the class of the last character
/// that is not one of them, so a walk is linear. It allocates nothing.
/// </remarks>
internal ref struct WordBreakEnumerator
{
	private readonly ReadOnlySpan<char> _text;
	private int _position;
	private WordBreakClass _previous;
	private WordBreakClass _effective;
	private WordBreakClass _beforeEffective;
	private int _regionalIndicators;

	/// <summary>Starts a walk at a position that is a boundary.</summary>
	/// <param name="text">The text.</param>
	/// <param name="position">The index of the first segment, 0 for the whole text.</param>
	internal WordBreakEnumerator(ReadOnlySpan<char> text, int position = 0)
	{
		_text = text;
		_position = position;
	}

	/// <summary>The index where the current segment starts.</summary>
	internal int Start { get; private set; }

	/// <summary>The index after the current segment.</summary>
	internal int End { get; private set; }

	/// <summary>Moves the walk to a boundary, so the next segment starts there.</summary>
	/// <param name="position">The boundary index.</param>
	internal void Seek(int position) => _position = position;

	/// <summary>Moves to the next segment.</summary>
	internal bool MoveNext()
	{
		if (_position >= _text.Length)
		{
			return false;
		}

		Start = _position;
		_previous = WordBreakClass.Other;
		_effective = WordBreakClass.Other;
		_beforeEffective = WordBreakClass.Other;
		_regionalIndicators = 0;
		int index = Start;
		bool first = true;

		while (index < _text.Length)
		{
			int codePoint = CodePoints.At(_text, index, out int length);
			byte value = WordBreakTable.Of(codePoint);
			WordBreakClass next = (WordBreakClass)(value & ~WordBreakTable.FLAG);

			if (!first && ShouldBreak(next, (value & WordBreakTable.FLAG) != 0, index + length))
			{
				break;
			}

			Absorb(next);
			first = false;
			index += length;
		}

		End = index;
		_position = index;
		return true;
	}

	private static bool IsHard(WordBreakClass value) =>
		value is WordBreakClass.CR or WordBreakClass.LF or WordBreakClass.Newline;

	private static bool IsIgnored(WordBreakClass value) =>
		value is WordBreakClass.Extend or WordBreakClass.Format or WordBreakClass.ZWJ;

	private static bool IsLetter(WordBreakClass value) =>
		value is WordBreakClass.ALetter or WordBreakClass.HebrewLetter;

	private bool ShouldBreak(WordBreakClass next, bool pictographic, int after)
	{
		if (_previous == WordBreakClass.CR && next == WordBreakClass.LF)
		{
			return false;
		}

		if (IsHard(_previous) || IsHard(next))
		{
			return true;
		}

		bool joined =
			(_previous == WordBreakClass.ZWJ && pictographic)
			|| (_previous == WordBreakClass.WSegSpace && next == WordBreakClass.WSegSpace)
			|| IsIgnored(next);

		return !joined && !Joins(WordPairs.Of(_effective, next), after);
	}

	private bool Joins(WordJoin join, int after) =>
		join switch
		{
			WordJoin.Always => true,
			WordJoin.IfLetterFollows => IsLetter(EffectiveAt(after)),
			WordJoin.IfHebrewFollows => EffectiveAt(after) == WordBreakClass.HebrewLetter,
			WordJoin.IfNumberFollows => EffectiveAt(after) == WordBreakClass.Numeric,
			WordJoin.IfLetterPrecedes => IsLetter(_beforeEffective),
			WordJoin.IfHebrewPrecedes => _beforeEffective == WordBreakClass.HebrewLetter,
			WordJoin.IfNumberPrecedes => _beforeEffective == WordBreakClass.Numeric,
			WordJoin.RegionalPair => (_regionalIndicators & 1) == 1,
			_ => false,
		};

	private void Absorb(WordBreakClass value)
	{
		_previous = value;

		if (IsIgnored(value))
		{
			return;
		}

		_regionalIndicators =
			value != WordBreakClass.RegionalIndicator ? 0
			: _effective == WordBreakClass.RegionalIndicator ? _regionalIndicators + 1
			: 1;
		_beforeEffective = _effective;
		_effective = value;
	}

	private readonly WordBreakClass EffectiveAt(int index)
	{
		while (index < _text.Length)
		{
			int codePoint = CodePoints.At(_text, index, out int length);
			WordBreakClass value = (WordBreakClass)(
				WordBreakTable.Of(codePoint) & ~WordBreakTable.FLAG
			);

			if (!IsIgnored(value))
			{
				return value;
			}

			index += length;
		}

		return WordBreakClass.Other;
	}
}
