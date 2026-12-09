namespace Auxil.Language.Segments;

/// <summary>Turns the word ranges of a text into strings and counts.</summary>
internal static class WordLists
{
	/// <summary>The words of a text, as typed.</summary>
	/// <param name="text">The text.</param>
	internal static List<string> Of(string text)
	{
		List<string> words = [];

		foreach (Range range in new WordRangeEnumerator(text))
		{
			words.Add(text[range]);
		}

		return words;
	}

	/// <summary>The number of words in a text.</summary>
	/// <param name="text">The text.</param>
	internal static int Count(string text)
	{
		int count = 0;

		WordRangeEnumerator ranges = new(text);

		while (ranges.MoveNext())
		{
			count++;
		}

		return count;
	}
}
