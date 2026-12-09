using Auxil.Language;
using ILanguage = Auxil.Language.ILanguage;

namespace Auxil.Tests.Language;

/// <summary>Walks the range enumerators of a language, which cannot be done inside a lambda.</summary>
internal static class WordRangeProbe
{
	public static List<Range> Ranges(ILanguage language, string text)
	{
		List<Range> ranges = [];

		foreach (Range range in language.WordRanges(text))
		{
			ranges.Add(range);
		}

		return ranges;
	}

	public static List<string> Substrings(ILanguage language, string text) =>
		[.. Ranges(language, text).Select(r => text[r])];

	public static List<Range> SentenceRanges(ILanguage language, string text)
	{
		List<Range> ranges = [];

		foreach (Range range in language.SentenceRanges(text))
		{
			ranges.Add(range);
		}

		return ranges;
	}

	public static long AllocatedBytes(ILanguage language, string text)
	{
		Walk(language, text);
		long before = GC.GetAllocatedBytesForCurrentThread();
		int count = Walk(language, text);
		long after = GC.GetAllocatedBytesForCurrentThread();
		return count > 0 ? after - before : -1;
	}

	public static long AllocatedSentenceBytes(ILanguage language, string text)
	{
		WalkSentences(language, text);
		long before = GC.GetAllocatedBytesForCurrentThread();
		int count = WalkSentences(language, text);
		long after = GC.GetAllocatedBytesForCurrentThread();
		return count > 0 ? after - before : -1;
	}

	private static int Walk(ILanguage language, string text)
	{
		int count = 0;
		WordRangeEnumerator words = language.WordRanges(text);

		while (words.MoveNext())
		{
			count += words.Current.End.Value - words.Current.Start.Value;
		}

		return count;
	}

	private static int WalkSentences(ILanguage language, string text)
	{
		int count = 0;
		SentenceRangeEnumerator sentences = language.SentenceRanges(text);

		while (sentences.MoveNext())
		{
			count += sentences.Current.End.Value - sentences.Current.Start.Value;
		}

		return count;
	}
}
