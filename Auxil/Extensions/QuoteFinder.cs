namespace Auxil.Extensions;

internal static class QuoteFinder
{
	/// <summary>Returns the text inside the first quoted segment, or an empty string when there is none.</summary>
	/// <param name="text">The text to search.</param>
	public static string FirstQuoted(string text)
	{
		for (int start = 0; start < text.Length; start++)
		{
			char closing = ClosingFor(text, start);

			if (closing == '\0')
			{
				continue;
			}

			int end = IndexOfClosing(text, start + 1, closing);

			if (end >= 0)
			{
				return text[(start + 1)..end];
			}
		}

		return string.Empty;
	}

	private static char ClosingFor(string text, int index) =>
		text[index] switch
		{
			'"' => '"',
			'“' => '”',
			'‘' => '’',
			'\'' when index == 0 || !char.IsLetterOrDigit(text[index - 1]) => '\'',
			_ => '\0',
		};

	private static int IndexOfClosing(string text, int from, char closing)
	{
		for (int i = from; i < text.Length; i++)
		{
			bool isApostropheInWord =
				closing is '\'' or '’' && i + 1 < text.Length && char.IsLetterOrDigit(text[i + 1]);

			if (text[i] == closing && !isApostropheInWord)
			{
				return i;
			}
		}

		return -1;
	}
}
