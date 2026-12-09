using System.Globalization;

namespace Auxil.Extensions;

internal static class GraphemeText
{
	private const char FIRST_COMBINING_CHAR = (char)0x0300;

	/// <summary>Whether every char of the text is its own grapheme cluster, so char operations are safe.</summary>
	/// <param name="text">The text to check.</param>
	public static bool IsOneCharPerGrapheme(string text)
	{
		for (int i = 0; i < text.Length; i++)
		{
			bool startsLineBreakPair =
				text[i] == '\r' && i + 1 < text.Length && text[i + 1] == '\n';

			if (text[i] >= FIRST_COMBINING_CHAR || startsLineBreakPair)
			{
				return false;
			}
		}

		return true;
	}

	/// <summary>Returns the number of grapheme clusters in the text.</summary>
	/// <param name="text">The text to measure.</param>
	public static int Count(string text) =>
		IsOneCharPerGrapheme(text) ? text.Length : new StringInfo(text).LengthInTextElements;

	/// <summary>Returns the start index of every grapheme cluster; a CRLF pair is split in two when asked.</summary>
	/// <param name="text">The text to split.</param>
	/// <param name="treatNewLineAsSingle">Whether a CRLF pair is one cluster.</param>
	public static int[] Starts(string text, bool treatNewLineAsSingle)
	{
		int[] starts = StringInfo.ParseCombiningCharacters(text);

		if (treatNewLineAsSingle)
		{
			return starts;
		}

		return starts
			.SelectMany(start =>
				text.AsSpan(start).StartsWith("\r\n") ? new[] { start, start + 1 } : [start]
			)
			.ToArray();
	}
}
