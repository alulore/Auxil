namespace Auxil.Language.Segments;

/// <summary>Turns the sentence ranges of a text into strings and counts.</summary>
internal static class SentenceLists
{
	/// <summary>The trimmed sentences of a text.</summary>
	/// <param name="text">The text.</param>
	/// <param name="abbreviations">The abbreviations that do not end a sentence.</param>
	internal static List<string> Of(string text, Abbreviations abbreviations)
	{
		List<string> sentences = [];

		foreach (Range range in new SentenceRangeEnumerator(text, abbreviations, true))
		{
			sentences.Add(text[range]);
		}

		return sentences;
	}

	/// <summary>The number of sentences in a text.</summary>
	/// <param name="text">The text.</param>
	/// <param name="abbreviations">The abbreviations that do not end a sentence.</param>
	internal static int Count(string text, Abbreviations abbreviations)
	{
		int count = 0;

		SentenceRangeEnumerator ranges = new(text, abbreviations, true);

		while (ranges.MoveNext())
		{
			count++;
		}

		return count;
	}
}
