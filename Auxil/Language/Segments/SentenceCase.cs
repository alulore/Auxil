using System.Globalization;
using System.Text;

namespace Auxil.Language.Segments;

/// <summary>
/// Capitalizes the first letter of every sentence in one pass. Sentences come from the sentence splitter with its
/// abbreviations matched without regard to case, so "Mr. smith" and "then mr. smith left" both keep "smith"
/// (<see cref="LanguageBase.CaseInsensitiveAbbreviations" /> says which entries count). A sentence that follows a
/// period and a space starts a sentence even in lower case ("it works. yes" gives "It works. Yes"), but one that
/// follows a period with no space does not ("file.txt"). Leading quotes, brackets, dashes and spaces are skipped,
/// so <c>'tis</c> becomes <c>'Tis</c>. A sentence that starts with a digit is left alone, and a sentence is only capitalized when it starts the text or
/// follows white space, which protects things like "?q=1" in an address.
/// </summary>
internal static class SentenceCase
{
	/// <summary>Capitalizes the sentences of a text.</summary>
	/// <param name="language">The language whose culture title-cases.</param>
	/// <param name="text">The text.</param>
	internal static string Apply(LanguageBase language, string text)
	{
		if (!language.HasCase)
		{
			return text;
		}

		Abbreviations abbreviations = language.CaseInsensitiveAbbreviations;
		StringBuilder? result = null;
		int copied = 0;

		foreach (Range range in new SentenceRangeEnumerator(text, abbreviations, false))
		{
			(int start, int length) = range.GetOffsetAndLength(text.Length);
			int index = FirstLetter(text, start, start + length);

			if (index < 0 || !StartsAfterSpace(text, start))
			{
				continue;
			}

			int size = StringInfo.GetNextTextElementLength(text.AsSpan(index));
			string head = text.Substring(index, size);
			string title = language.Culture.TextInfo.ToTitleCase(head);

			if (title == head)
			{
				continue;
			}

			result ??= new StringBuilder(text.Length);
			result.Append(text, copied, index - copied).Append(title);
			copied = index + size;
		}

		return result is null ? text : result.Append(text, copied, text.Length - copied).ToString();
	}

	private static bool StartsAfterSpace(string text, int start) =>
		start == 0 || char.IsWhiteSpace(text[start - 1]);

	private static int FirstLetter(string text, int start, int end)
	{
		int index = start;

		while (index < end)
		{
			Rune.DecodeFromUtf16(text.AsSpan(index, end - index), out Rune rune, out int size);

			if (Rune.IsLetter(rune))
			{
				return index;
			}

			if (Rune.IsNumber(rune))
			{
				return -1;
			}

			index += size;
		}

		return -1;
	}
}
