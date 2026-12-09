using System.Globalization;
using System.Text;

namespace Auxil.Language;

/// <summary>Small text helpers shared by the English grammar methods.</summary>
internal static class EnglishText
{
	/// <summary>Checks the text is not null, empty or white space and trims it.</summary>
	public static string Require(string? text, string parameter)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(text, parameter);
		return text.Trim();
	}

	/// <summary>Whether the character is a letter, a digit or a combining mark that belongs to the letter before it.</summary>
	public static bool IsWordCharacter(char c) =>
		char.IsLetterOrDigit(c)
		|| char.GetUnicodeCategory(c)
			is UnicodeCategory.NonSpacingMark
				or UnicodeCategory.SpacingCombiningMark;

	/// <summary>The lower-case base letter of a character: <c>É</c> is <c>e</c>.</summary>
	public static char BaseLetter(char c)
	{
		char lower = char.ToLowerInvariant(c);
		return lower < 128 ? lower : lower.ToString().Normalize(NormalizationForm.FormD)[0];
	}

	/// <summary>Whether the character is a vowel letter, ignoring accents and case.</summary>
	public static bool IsVowel(char c) => BaseLetter(c) is 'a' or 'e' or 'i' or 'o' or 'u';

	/// <summary>Whether the word is an acronym: two to five letters, all upper case.</summary>
	public static bool IsAcronym(string word) =>
		word.Length is >= 2 and <= 5 && word.All(c => char.IsLetter(c) && char.IsUpper(c));

	/// <summary>Whether the word has two or more cased letters and all of them are upper case.</summary>
	public static bool IsShouting(string word)
	{
		int letters = 0;

		foreach (char c in word)
		{
			if (char.IsLower(c))
			{
				return false;
			}

			if (char.IsUpper(c))
			{
				letters++;
			}
		}

		return letters >= 2;
	}

	/// <summary>
	/// Gives <paramref name="result" /> (made from the lower-case <paramref name="lower" />) the capitalization of
	/// <paramref name="original" />: the shared start keeps the original letters, an all-caps word gets an all-caps
	/// ending.
	/// </summary>
	public static string MatchCase(string original, string lower, string result)
	{
		if (IsShouting(original))
		{
			return result.ToUpperInvariant();
		}

		int shared = 0;

		while (shared < lower.Length && shared < result.Length && lower[shared] == result[shared])
		{
			shared++;
		}

		return string.Concat(original.AsSpan(0, shared), result.AsSpan(shared));
	}

	/// <summary>The text written like the original: all caps if the original is, else capitalized if it starts with a capital.</summary>
	public static string CaseLike(string original, string text)
	{
		if (IsShouting(original))
		{
			return text.ToUpperInvariant();
		}

		return char.IsUpper(original[0]) ? char.ToUpperInvariant(text[0]) + text[1..] : text;
	}

	/// <summary>Whether the word ends in a sibilant, so a suffix s becomes es.</summary>
	public static bool EndsInSibilant(string lower) =>
		lower is [.., 's' or 'x' or 'z']
		|| lower.EndsWith("ch", StringComparison.Ordinal)
		|| lower.EndsWith("sh", StringComparison.Ordinal);

	/// <summary>Whether the word ends in a consonant followed by the given letter.</summary>
	public static bool EndsInConsonantAnd(string lower, char last) =>
		lower.Length >= 2
		&& lower[^1] == last
		&& (!IsVowel(lower[^2]) || (lower[^2] == 'u' && lower.Length >= 3 && lower[^3] == 'q'));

	/// <summary>The index after the last space or hyphen, or 0.</summary>
	public static int LastWordStart(string text) => text.AsSpan().LastIndexOfAny(' ', '-') + 1;

	/// <summary>The index where the first grapheme of the text ends.</summary>
	public static int FirstGraphemeLength(string text) => StringInfo.GetNextTextElementLength(text);
}
