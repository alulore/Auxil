using System.Runtime.InteropServices;

namespace Auxil.Language.Segments;

/// <summary>
/// Counts distinct words and word frequencies. A word is compared lower-cased with the language's culture, with
/// a right single quotation mark (U+2019) read as an apostrophe. Words never hold the apostrophes or quote marks
/// around them: "'tis" is "tis", "Jones'" is "jones" and "‘curly’" is "curly". Apostrophes inside a word stay.
/// </summary>
internal static class WordStatistics
{
	/// <summary>The words as comparison keys.</summary>
	/// <param name="language">The language whose culture lower-cases.</param>
	/// <param name="text">The text.</param>
	internal static List<string> Keys(LanguageBase language, string text)
	{
		List<string> keys = [];

		foreach (Range range in new WordRangeEnumerator(text))
		{
			keys.Add(Key(language, text[range]));
		}

		return keys;
	}

	/// <summary>The number of different words, ignoring case.</summary>
	/// <param name="language">The language whose culture lower-cases.</param>
	/// <param name="text">The text.</param>
	internal static int Unique(LanguageBase language, string text) =>
		Keys(language, text).ToHashSet(StringComparer.Ordinal).Count;

	/// <summary>How often each word occurs, ignoring case.</summary>
	/// <param name="language">The language whose culture lower-cases.</param>
	/// <param name="text">The text.</param>
	internal static Dictionary<string, int> Frequency(LanguageBase language, string text)
	{
		Dictionary<string, int> frequency = [];

		foreach (string key in Keys(language, text))
		{
			CollectionsMarshal.GetValueRefOrAddDefault(frequency, key, out _)++;
		}

		return frequency;
	}

	private static string Key(LanguageBase language, string word) =>
		language.Culture.TextInfo.ToLower(word.Replace('’', '\''));
}
