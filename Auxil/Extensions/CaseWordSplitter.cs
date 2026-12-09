using System.Globalization;
using System.Text;

namespace Auxil.Extensions;

/// <summary>Splits text into the words that the casing converters rejoin.</summary>
internal static class CaseWordSplitter
{
	/// <summary>
	/// Splits the text into words. Anything that is not a letter or number separates words, a word also ends
	/// before an uppercase letter that follows a lowercase letter, before the last uppercase letter of an
	/// acronym that is followed by a lowercase letter, and where letters meet digits.
	/// </summary>
	/// <param name="text">The text to split.</param>
	public static List<string> Split(string text)
	{
		List<string> elements = [];
		TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(text);

		while (enumerator.MoveNext())
		{
			elements.Add(enumerator.GetTextElement());
		}

		CaseWordKind[] kinds = elements.Select(CaseWordKindOf).ToArray();
		List<string> words = [];
		StringBuilder word = new();

		for (int i = 0; i < elements.Count; i++)
		{
			if (kinds[i] == CaseWordKind.Separator)
			{
				Flush(words, word);
				continue;
			}

			if (word.Length > 0 && StartsNewWord(kinds, i))
			{
				Flush(words, word);
			}

			word.Append(elements[i]);
		}

		Flush(words, word);

		return words;
	}

	private static CaseWordKind CaseWordKindOf(string element)
	{
		Rune rune = Rune.GetRuneAt(element, 0);

		if (Rune.IsNumber(rune))
		{
			return CaseWordKind.Digit;
		}

		if (!Rune.IsLetter(rune))
		{
			return CaseWordKind.Separator;
		}

		bool isUpper =
			Rune.IsUpper(rune) || Rune.GetUnicodeCategory(rune) == UnicodeCategory.TitlecaseLetter;

		return isUpper ? CaseWordKind.Upper : CaseWordKind.Lower;
	}

	private static bool StartsNewWord(CaseWordKind[] kinds, int index)
	{
		CaseWordKind previous = kinds[index - 1];
		CaseWordKind current = kinds[index];

		if ((previous == CaseWordKind.Digit) != (current == CaseWordKind.Digit))
		{
			return true;
		}

		if (current != CaseWordKind.Upper)
		{
			return false;
		}

		bool endsAcronym =
			previous == CaseWordKind.Upper
			&& index + 1 < kinds.Length
			&& kinds[index + 1] == CaseWordKind.Lower;

		return previous == CaseWordKind.Lower || endsAcronym;
	}

	private static void Flush(List<string> words, StringBuilder word)
	{
		if (word.Length == 0)
		{
			return;
		}

		words.Add(word.ToString());
		word.Clear();
	}
}
