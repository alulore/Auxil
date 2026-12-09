namespace Auxil.Language.Segments;

/// <summary>Reads code points from UTF-16 text. A lone surrogate is read as itself, so bad input never throws.</summary>
internal static class CodePoints
{
	/// <summary>The code point that starts at an index.</summary>
	/// <param name="text">The text.</param>
	/// <param name="index">The index of the first UTF-16 unit.</param>
	/// <param name="length">The number of UTF-16 units it takes: 1 or 2.</param>
	internal static int At(ReadOnlySpan<char> text, int index, out int length)
	{
		char first = text[index];

		if (
			char.IsHighSurrogate(first)
			&& index + 1 < text.Length
			&& char.IsLowSurrogate(text[index + 1])
		)
		{
			length = 2;
			return char.ConvertToUtf32(first, text[index + 1]);
		}

		length = 1;
		return first;
	}
}
