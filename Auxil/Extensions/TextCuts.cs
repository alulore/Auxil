namespace Auxil.Extensions;

internal static class TextCuts
{
	/// <summary>Returns how many UTF-16 units the first <paramref name="count"/> graphemes of the text take up.</summary>
	/// <param name="text">The text.</param>
	/// <param name="count">The number of graphemes to cut off the start.</param>
	/// <param name="treatNewLineAsSingle">Whether a CRLF pair counts as one character.</param>
	public static int LeftCutLength(string text, int count, bool treatNewLineAsSingle)
	{
		int[] starts = GraphemeText.Starts(text, treatNewLineAsSingle);

		return count >= starts.Length ? text.Length : starts[count];
	}

	/// <summary>Returns how many UTF-16 units the last <paramref name="count"/> graphemes of the text take up.</summary>
	/// <param name="text">The text.</param>
	/// <param name="count">The number of graphemes to cut off the end.</param>
	/// <param name="treatNewLineAsSingle">Whether a CRLF pair counts as one character.</param>
	public static int RightCutLength(string text, int count, bool treatNewLineAsSingle)
	{
		int[] starts = GraphemeText.Starts(text, treatNewLineAsSingle);

		return count >= starts.Length ? text.Length : text.Length - starts[^count];
	}
}
