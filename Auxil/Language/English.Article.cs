using Auxil.Language.Generated;

namespace Auxil.Language;

public sealed partial class English
{
	private const string LETTER_NAMES_WITH_VOWEL_SOUND = "aefhilmnorsx";
	private const int MAX_ACRONYM_LENGTH = 5;

	/// <summary>
	/// The indefinite article that fits the start of a phrase, by sound and not by letter: "an hour", "a unicorn",
	/// "an FBI agent", "a URL", "an 8-year-old", "an 11", "a one-eyed cat", "an X-ray". Leading white space and
	/// symbols such as quotes or <c>$</c> are skipped.
	/// <list type="bullet">
	/// <item>Words: a vowel letter gives "an" except the listed yoo and w sounds (uni-, use-, eu-, one, once...), and
	/// a few silent-h words (hour, honest, honor, heir) give "an". An accented vowel counts as its base letter.</item>
	/// <item>Letters and acronyms: a single letter, a dotted acronym (<c>F.B.I.</c>) or an all-caps word of up to five
	/// letters is read by letter name, so A E F H I L M N O R S X give "an". Acronyms said as words (NASA, NATO,
	/// LASER) are listed and give "a". A shouted ordinary word of up to five letters is read as an acronym.</item>
	/// <item>Digits: the number is read as it is spoken, so 8, 11, 18, 80 to 89, 800 and 8,000 give "an".</item>
	/// <item>Text that does not start with a letter or digit, and non-Latin scripts, give "a". "An historic" is not
	/// produced: h is a consonant unless the word is listed.</item>
	/// </list>
	/// </summary>
	/// <param name="phrase">The phrase the article goes before.</param>
	/// <exception cref="ArgumentException">The phrase is empty or white space.</exception>
	public string IndefiniteArticle(string phrase) =>
		StartsWithVowelSound(EnglishText.Require(phrase, nameof(phrase))) ? "an" : "a";

	/// <summary>
	/// The phrase with its indefinite article in front: "an hour", "a unicorn", "an 11". See
	/// <see cref="IndefiniteArticle" /> for the rules. Leading and trailing white space is removed.
	/// </summary>
	/// <param name="phrase">The phrase.</param>
	/// <exception cref="ArgumentException">The phrase is empty or white space.</exception>
	public string WithArticle(string phrase)
	{
		string text = EnglishText.Require(phrase, nameof(phrase));
		return $"{(StartsWithVowelSound(text) ? "an" : "a")} {text}";
	}

	private bool StartsWithVowelSound(string text)
	{
		int start = 0;

		while (start < text.Length && !char.IsLetterOrDigit(text[start]))
		{
			start++;
		}

		if (start == text.Length)
		{
			return false;
		}

		int end = start;

		while (end < text.Length && IsTokenCharacter(text[end]))
		{
			end++;
		}

		string token = text[start..end];
		return char.IsDigit(token[0])
			? DigitsStartWithVowelSound(token)
			: LettersStartWithVowelSound(token);
	}

	private static bool IsTokenCharacter(char c) =>
		char.IsLetterOrDigit(c) || c is '.' or '\'' or '’' or ',';

	private bool LettersStartWithVowelSound(string raw)
	{
		string token = raw.TrimEnd('.', ',', '\'', '’');
		token = token.Length == 0 ? raw : token;
		bool dotted = IsDottedAcronym(raw);
		string letters = dotted ? raw.Replace(".", string.Empty, StringComparison.Ordinal) : token;
		string lower = Culture.TextInfo.ToLower(letters);

		if (dotted || letters.Length == 1)
		{
			return IsLetterNameWithVowelSound(letters[0]);
		}

		bool acronym =
			letters.Length <= MAX_ACRONYM_LENGTH
			&& letters.All(c => !char.IsLower(c))
			&& letters.Any(char.IsUpper);

		if (acronym)
		{
			return !EnglishWords.ArticleAcronymWords.Contains(lower)
				&& !EnglishWords.ArticleAWords.Contains(lower)
				&& IsLetterNameWithVowelSound(letters[0]);
		}

		return !EnglishWords.ArticleAWords.Contains(lower)
			&& !EnglishWords.ArticleAPrefixes.Any(p =>
				lower.StartsWith(p, StringComparison.Ordinal)
			)
			&& (
				EnglishWords.ArticleAnPrefixes.Any(p =>
					lower.StartsWith(p, StringComparison.Ordinal)
				) || EnglishText.IsVowel(lower[0])
			);
	}

	private static bool IsDottedAcronym(string token)
	{
		string trimmed = token.TrimEnd('.');

		if (trimmed.Length < 3)
		{
			return false;
		}

		for (int i = 0; i < trimmed.Length; i++)
		{
			bool letterSlot = i % 2 == 0;

			if (letterSlot ? !char.IsLetter(trimmed[i]) : trimmed[i] != '.')
			{
				return false;
			}
		}

		return trimmed.Length % 2 == 1;
	}

	private static bool IsLetterNameWithVowelSound(char letter) =>
		LETTER_NAMES_WITH_VOWEL_SOUND.Contains(
			EnglishText.BaseLetter(letter),
			StringComparison.Ordinal
		);

	private static bool DigitsStartWithVowelSound(string token)
	{
		string number = string.Concat(
			token.TakeWhile(c => char.IsDigit(c) || c == ',').Where(char.IsDigit)
		);
		number = number.TrimStart('0');

		if (number.Length == 0)
		{
			return false;
		}

		int remainder = number.Length % 3;
		bool eighty = number[0] == '8';
		bool eleven = number.StartsWith("11", StringComparison.Ordinal);
		bool eighteen = number.StartsWith("18", StringComparison.Ordinal);
		return remainder == 2 ? eighty || eleven || eighteen : eighty;
	}
}
