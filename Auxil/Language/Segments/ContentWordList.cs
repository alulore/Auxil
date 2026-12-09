namespace Auxil.Language.Segments;

/// <summary>The words of a text that carry its meaning: lower-cased, without stop words, stemmed.</summary>
internal static class ContentWordList
{
	/// <summary>The content words of a text, in order.</summary>
	/// <param name="language">The language that lower-cases, knows its stop words and stems.</param>
	/// <param name="text">The text.</param>
	internal static List<string> Of(LanguageBase language, string text)
	{
		List<string> words = [];

		foreach (string key in WordStatistics.Keys(language, text))
		{
			if (!language.IsStopWord(key))
			{
				words.Add(language.Stem(key));
			}
		}

		return words;
	}
}
