using Auxil.Language.Segments;

namespace Auxil.Language;

/// <summary>
/// Walks the sentences of a text as trimmed ranges without allocating: use it in a <c>foreach</c> over
/// <see cref="ILanguage.SentenceRanges" />. Sentences follow UAX #29, except that a break right after an
/// abbreviation the language lists in CLDR ("Mr.", "z.B.") is suppressed. Segments that are only white space
/// are skipped.
/// </summary>
[PublicAPI]
public ref struct SentenceRangeEnumerator
{
	private readonly ReadOnlySpan<char> _text;
	private readonly Abbreviations _abbreviations;
	private SentenceBreakEnumerator _segments;

	internal SentenceRangeEnumerator(
		ReadOnlySpan<char> text,
		Abbreviations abbreviations,
		bool lowerCaseContinues
	)
	{
		_text = text;
		_abbreviations = abbreviations;
		_segments = new SentenceBreakEnumerator(text, lowerCaseContinues);
		Current = default;
	}

	/// <summary>The range of the current sentence in the text, without white space at either end.</summary>
	public Range Current { get; private set; }

	/// <summary>Returns the enumerator itself so the struct works in a <c>foreach</c>.</summary>
	public readonly SentenceRangeEnumerator GetEnumerator() => this;

	/// <summary>Moves to the next sentence.</summary>
	public bool MoveNext()
	{
		while (_segments.MoveNext())
		{
			int start = _segments.Start;
			int end = _segments.End;

			while (end < _text.Length && _abbreviations.EndsBefore(_text, end))
			{
				_segments.MoveNext();
				end = _segments.End;
			}

			ReadOnlySpan<char> segment = _text[start..end];
			ReadOnlySpan<char> body = segment.Trim();

			if (body.IsEmpty)
			{
				continue;
			}

			int offset = start + segment.Length - segment.TrimStart().Length;
			Current = offset..(offset + body.Length);
			return true;
		}

		return false;
	}
}
