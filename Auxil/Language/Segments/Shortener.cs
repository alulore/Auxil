using System.Globalization;
using System.Text;

namespace Auxil.Language.Segments;

/// <summary>
/// Shortens text to a number of graphemes. The cut is at the last word boundary that fits, where a boundary has
/// to be a UAX #29 word boundary outside a tailored word (so "well-known" is never cut at the hyphen) and a grapheme boundary, so no emoji, flag or combining mark is ever split.
/// Languages whose words are single characters (Japanese, Chinese) cut at any grapheme.
/// </summary>
internal static class Shortener
{
	/// <summary>Shortens a text.</summary>
	/// <param name="language">The language that says how its words are cut.</param>
	/// <param name="text">The text.</param>
	/// <param name="maxLength">The most graphemes the result may have, the ellipsis included.</param>
	/// <param name="ellipsis">The text that marks the cut.</param>
	internal static string Shorten(
		LanguageBase language,
		string text,
		int maxLength,
		string ellipsis
	)
	{
		int ellipsisLength = Graphemes(ellipsis, int.MaxValue);
		ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, ellipsisLength);

		if (Graphemes(text, maxLength + 1) <= maxLength)
		{
			return text;
		}

		(int graphemeCut, int wordCut) = Cuts(language, text, maxLength - ellipsisLength);
		int cut = TrimEnd(text, wordCut, true);

		if (cut == 0)
		{
			cut = TrimEnd(text, graphemeCut, false);
		}

		return string.Concat(text.AsSpan(0, cut), ellipsis);
	}

	private static int Graphemes(string text, int limit)
	{
		int count = 0;
		int index = 0;

		while (index < text.Length && count < limit)
		{
			index += StringInfo.GetNextTextElementLength(text.AsSpan(index));
			count++;
		}

		return count;
	}

	private static (int Grapheme, int Word) Cuts(LanguageBase language, string text, int budget)
	{
		WordBreakEnumerator words = new(text);
		int wordEnd = words.MoveNext() ? words.End : text.Length;
		WordRangeEnumerator joined = new(text);
		int joinedStart = 0;
		int joinedEnd = 0;
		int index = 0;
		int word = 0;

		for (int count = 0; count < budget; count++)
		{
			index += StringInfo.GetNextTextElementLength(text.AsSpan(index));

			while (wordEnd < index && words.MoveNext())
			{
				wordEnd = words.End;
			}

			while (joinedEnd < index && joined.MoveNext())
			{
				(joinedStart, joinedEnd) = (joined.Current.Start.Value, joined.Current.End.Value);
			}

			bool insideWord = joinedStart < index && index < joinedEnd;

			if (language.WordsAreCharacters || (wordEnd == index && !insideWord))
			{
				word = index;
			}
		}

		return (index, word);
	}

	private static int TrimEnd(string text, int end, bool punctuation)
	{
		while (end > 0)
		{
			Rune.DecodeLastFromUtf16(text.AsSpan(0, end), out Rune last, out int size);

			if (!Rune.IsWhiteSpace(last) && !(punctuation && Rune.IsPunctuation(last)))
			{
				break;
			}

			end -= size;
		}

		return end;
	}
}
