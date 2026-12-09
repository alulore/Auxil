namespace Auxil.Extensions;

internal static class TextCuts
{
	/// <summary>Returns how many UTF-16 units the last <paramref name="count"/> characters of the text take up.</summary>
	/// <param name="text">The text, or its tail when only the tail is known.</param>
	/// <param name="count">The number of characters to cut off the end.</param>
	/// <param name="treatNewLineAsSingle">Whether a CRLF pair counts as one character.</param>
	public static int RightCutLength(ReadOnlySpan<char> text, int count, bool treatNewLineAsSingle)
	{
		int index = text.Length;
		int removed = 0;

		while (index > 0 && removed < count)
		{
			bool isLineBreak =
				treatNewLineAsSingle
				&& index >= 2
				&& text[index - 2] == '\r'
				&& text[index - 1] == '\n';

			index -= isLineBreak ? 2 : 1;
			removed++;
		}

		return text.Length - index;
	}
}
