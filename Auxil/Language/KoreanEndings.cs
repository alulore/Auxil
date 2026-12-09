using System.Globalization;
using System.Text;

namespace Auxil.Language;

/// <summary>Finds how a Korean word ends, from the Unicode Hangul syllable arithmetic and the Korean reading of numbers.</summary>
internal static class KoreanEndings
{
	private const char FIRST_SYLLABLE = '가';
	private const char LAST_SYLLABLE = '힣';
	private const int FINAL_COUNT = 28;
	private const int RIEUL_FINAL = 8;

	/// <summary>The last spoken sound of 영 일 이 삼 사 오 육 칠 팔 구, for the digits 0 to 9.</summary>
	private static readonly KoreanEnding[] Digits =
	[
		KoreanEnding.Consonant,
		KoreanEnding.Rieul,
		KoreanEnding.Vowel,
		KoreanEnding.Consonant,
		KoreanEnding.Vowel,
		KoreanEnding.Vowel,
		KoreanEnding.Consonant,
		KoreanEnding.Rieul,
		KoreanEnding.Rieul,
		KoreanEnding.Vowel,
	];

	/// <summary>The last spoken sound of 십 백 천, for 1 to 3 trailing zeros.</summary>
	private static readonly KoreanEnding[] SmallUnits =
	[
		KoreanEnding.Consonant,
		KoreanEnding.Consonant,
		KoreanEnding.Consonant,
	];

	/// <summary>The last spoken sound of 만 억 조 경 해 자 양 구 간 정 재 극, one per four trailing zeros.</summary>
	private static readonly KoreanEnding[] LargeUnits =
	[
		KoreanEnding.Consonant,
		KoreanEnding.Consonant,
		KoreanEnding.Vowel,
		KoreanEnding.Consonant,
		KoreanEnding.Vowel,
		KoreanEnding.Vowel,
		KoreanEnding.Consonant,
		KoreanEnding.Vowel,
		KoreanEnding.Consonant,
		KoreanEnding.Consonant,
		KoreanEnding.Vowel,
		KoreanEnding.Consonant,
	];

	/// <summary>How the word ends. The text is normalized to composed Hangul first, so decomposed jamo work.</summary>
	public static KoreanEnding Of(string word)
	{
		string text = word.Normalize(NormalizationForm.FormC);
		int[] starts = StringInfo.ParseCombiningCharacters(text);
		string last = text[starts[^1]..];

		return last.Length != 1 ? KoreanEnding.Unknown
			: last[0] is >= FIRST_SYLLABLE and <= LAST_SYLLABLE ? OfSyllable(last[0])
			: char.IsAsciiDigit(last[0]) ? OfNumber(text)
			: KoreanEnding.Unknown;
	}

	private static KoreanEnding OfSyllable(char syllable) =>
		((syllable - FIRST_SYLLABLE) % FINAL_COUNT) switch
		{
			0 => KoreanEnding.Vowel,
			RIEUL_FINAL => KoreanEnding.Rieul,
			_ => KoreanEnding.Consonant,
		};

	/// <summary>The sound of the number at the end of the text, as it is read aloud: 10 is 십 and 100000 is 십만.</summary>
	private static KoreanEnding OfNumber(string text)
	{
		int start = text.Length;

		while (start > 0 && (char.IsAsciiDigit(text[start - 1]) || text[start - 1] is ',' or '.'))
		{
			start--;
		}

		string token = text[start..];

		if (token.Contains('.', StringComparison.Ordinal))
		{
			return Digits[token[^1] - '0'];
		}

		string trimmed = token.Replace(",", "", StringComparison.Ordinal).TrimStart('0');
		int zeros = trimmed.Length - trimmed.TrimEnd('0').Length;

		return trimmed.Length == 0 ? Digits[0]
			: zeros == 0 ? Digits[trimmed[^1] - '0']
			: zeros < 4 ? SmallUnits[zeros - 1]
			: zeros / 4 <= LargeUnits.Length ? LargeUnits[(zeros / 4) - 1]
			: KoreanEnding.Unknown;
	}
}
