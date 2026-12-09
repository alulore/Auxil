using Auxil.Language.Generated;

namespace Auxil.Language.Segments;

/// <summary>
/// The sentence boundaries of UAX #29, rules SB1 to SB998, as a range after range walk over UTF-16 text.
/// </summary>
/// <remarks>
/// Implements the rules of Unicode Standard Annex #29, Sentence Boundaries
/// (<see href="https://www.unicode.org/reports/tr29/#Sentence_Boundaries" />), written from the specification text.
/// SB5 (ignore Extend and Format) is applied by keeping the class of the last character that is not one of them,
/// and the look-ahead of SB8 is scanned once per terminator, so a walk is linear. It allocates nothing.
/// </remarks>
internal ref struct SentenceBreakEnumerator
{
	private readonly ReadOnlySpan<char> _text;
	private readonly bool _lowerCaseContinues;
	private int _position;
	private SentenceBreakClass _previous;
	private SentenceBreakClass _effective;
	private SentenceBreakClass _beforeEffective;
	private SentenceStage _stage;
	private bool _terminatorIsPeriod;
	private bool? _lowerFollows;

	/// <summary>Starts a walk at the beginning of the text.</summary>
	/// <param name="text">The text.</param>
	/// <param name="lowerCaseContinues">
	/// Whether SB8 applies in full: a period, closing punctuation and spaces followed by a lower case
	/// letter do not end the sentence. When false SB8 only applies when no space follows the period, so
	/// "it works. yes" is two sentences but "file.txt" is one.
	/// </param>
	internal SentenceBreakEnumerator(ReadOnlySpan<char> text, bool lowerCaseContinues = true)
	{
		_text = text;
		_lowerCaseContinues = lowerCaseContinues;
	}

	/// <summary>The index where the current segment starts.</summary>
	internal int Start { get; private set; }

	/// <summary>The index after the current segment.</summary>
	internal int End { get; private set; }

	/// <summary>Moves to the next segment.</summary>
	internal bool MoveNext()
	{
		if (_position >= _text.Length)
		{
			return false;
		}

		Start = _position;
		_previous = SentenceBreakClass.Other;
		_effective = SentenceBreakClass.Other;
		_beforeEffective = SentenceBreakClass.Other;
		_stage = SentenceStage.None;
		_lowerFollows = null;
		int index = Start;

		while (index < _text.Length)
		{
			int codePoint = CodePoints.At(_text, index, out int length);
			SentenceBreakClass next = (SentenceBreakClass)SentenceBreakTable.Of(codePoint);

			if (index > Start && ShouldBreak(next, index))
			{
				break;
			}

			Absorb(next);
			index += length;
		}

		End = index;
		_position = index;
		return true;
	}

	private static bool IsParagraphSeparator(SentenceBreakClass value) =>
		value is SentenceBreakClass.Sep or SentenceBreakClass.CR or SentenceBreakClass.LF;

	private static bool IsTerminator(SentenceBreakClass value) =>
		value is SentenceBreakClass.STerm or SentenceBreakClass.ATerm;

	private bool ShouldBreak(SentenceBreakClass next, int index)
	{
		if (_previous == SentenceBreakClass.CR && next == SentenceBreakClass.LF)
		{
			return false;
		}

		if (IsParagraphSeparator(_previous))
		{
			return true;
		}

		bool joined =
			next is SentenceBreakClass.Extend or SentenceBreakClass.Format
			|| JoinsAfterPeriod(next)
			|| _stage == SentenceStage.None;

		return !joined && BreaksAfterTerminator(next, index);
	}

	private bool JoinsAfterPeriod(SentenceBreakClass next) =>
		_effective == SentenceBreakClass.ATerm
		&& (
			next == SentenceBreakClass.Numeric
			|| (
				next == SentenceBreakClass.Upper
				&& _beforeEffective is SentenceBreakClass.Upper or SentenceBreakClass.Lower
			)
		);

	private bool BreaksAfterTerminator(SentenceBreakClass next, int index)
	{
		bool lowerApplies =
			_terminatorIsPeriod && (_lowerCaseContinues || _stage == SentenceStage.Terminated);

		bool joined =
			(lowerApplies && LowerFollows(index))
			|| next == SentenceBreakClass.SContinue
			|| IsTerminator(next)
			|| next is SentenceBreakClass.Sp
			|| IsParagraphSeparator(next)
			|| (_stage == SentenceStage.Terminated && next == SentenceBreakClass.Close);

		return !joined;
	}

	private bool LowerFollows(int index)
	{
		_lowerFollows ??= ScanForLower(index);
		return _lowerFollows.Value;
	}

	private readonly bool ScanForLower(int index)
	{
		while (index < _text.Length)
		{
			int codePoint = CodePoints.At(_text, index, out int length);
			SentenceBreakClass value = (SentenceBreakClass)SentenceBreakTable.Of(codePoint);

			if (value == SentenceBreakClass.Lower)
			{
				return true;
			}

			if (
				value is SentenceBreakClass.OLetter or SentenceBreakClass.Upper
				|| IsParagraphSeparator(value)
				|| IsTerminator(value)
			)
			{
				return false;
			}

			index += length;
		}

		return false;
	}

	private void Absorb(SentenceBreakClass value)
	{
		_previous = value;

		if (value is SentenceBreakClass.Extend or SentenceBreakClass.Format)
		{
			return;
		}

		_beforeEffective = _effective;
		_effective = value;

		if (IsTerminator(value))
		{
			_stage = SentenceStage.Terminated;
			_terminatorIsPeriod = value == SentenceBreakClass.ATerm;
			_lowerFollows = null;
			return;
		}

		_stage = value switch
		{
			SentenceBreakClass.Close when _stage == SentenceStage.Terminated =>
				SentenceStage.Terminated,
			SentenceBreakClass.Sp when _stage != SentenceStage.None => SentenceStage.Spaced,
			_ => SentenceStage.None,
		};
	}
}
