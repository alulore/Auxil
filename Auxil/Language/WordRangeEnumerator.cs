using System.Text;
using Auxil.Language.Segments;

namespace Auxil.Language;

/// <summary>
/// Walks the words of a text as ranges without allocating: use it in a <c>foreach</c> over
/// <see cref="ILanguage.WordRanges" />. A word is a UAX #29 word segment that holds a letter, a number or an
/// ideograph; spaces and punctuation are skipped. Letters on both sides of a hyphen (U+002D, U+2010, U+2011)
/// make one word, so "well-known" is one word.
/// </summary>
[PublicAPI]
public ref struct WordRangeEnumerator
{
	private readonly ReadOnlySpan<char> _text;
	private WordBreakEnumerator _segments;

	internal WordRangeEnumerator(ReadOnlySpan<char> text)
	{
		_text = text;
		_segments = new WordBreakEnumerator(text);
		Current = default;
	}

	/// <summary>The range of the current word in the text.</summary>
	public Range Current { get; private set; }

	/// <summary>Returns the enumerator itself so the struct works in a <c>foreach</c>.</summary>
	public readonly WordRangeEnumerator GetEnumerator() => this;

	/// <summary>Moves to the next word.</summary>
	public bool MoveNext()
	{
		while (_segments.MoveNext())
		{
			int start = _segments.Start;

			if (!HoldsWord(_text[start.._segments.End]))
			{
				continue;
			}

			int end = JoinHyphenated(_segments.End);
			_segments.Seek(end);
			Current = start..end;
			return true;
		}

		return false;
	}

	private static bool HoldsWord(ReadOnlySpan<char> segment)
	{
		foreach (char unit in segment)
		{
			if (char.IsAsciiLetterOrDigit(unit))
			{
				return true;
			}
		}

		return HoldsRuneWord(segment);
	}

	private static bool HoldsRuneWord(ReadOnlySpan<char> segment)
	{
		foreach (Rune rune in segment.EnumerateRunes())
		{
			if (Rune.IsLetter(rune) || Rune.IsNumber(rune))
			{
				return true;
			}
		}

		return false;
	}

	private static bool IsHyphen(char value) => value is '-' or '‐' or '‑';

	private readonly int JoinHyphenated(int end)
	{
		while (
			end + 1 < _text.Length
			&& IsHyphen(_text[end])
			&& EndsWithLetter(end)
			&& StartsWithLetter(end + 1)
		)
		{
			WordBreakEnumerator next = new(_text, end + 1);
			end = next.MoveNext() ? next.End : _text.Length;
		}

		return end;
	}

	private readonly bool EndsWithLetter(int end)
	{
		Rune.DecodeLastFromUtf16(_text[..end], out Rune last, out _);
		return Rune.IsLetter(last);
	}

	private readonly bool StartsWithLetter(int start)
	{
		Rune.DecodeFromUtf16(_text[start..], out Rune first, out _);
		return Rune.IsLetter(first);
	}
}
