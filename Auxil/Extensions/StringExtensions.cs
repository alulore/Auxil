using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Auxil.Common.Text;
using Auxil.Utilities;

namespace Auxil.Extensions;

/// <summary>Provides a rich set of string manipulation helpers, including case conversions, text analysis, and splitting.</summary>
[PublicAPI]
public static class StringExtensions
{
	private const string BRACES_REGEX_PATTERN = @"\{([^}]+)\}";
	private static readonly List<char> Punctuations =
	[
		'.',
		',',
		':',
		';',
		'?',
		'!',
		'"',
		'\'',
		'(',
		')',
		'[',
		']',
		'{',
		'}',
		'-',
		'_',
		'/',
		'\\',
		'|',
		'+',
		'=',
		'*',
		'&',
		'%',
		'$',
		'#',
		'@',
		'^',
		'~',
	];

	/// <param name="text">The text to search.</param>
	extension(string text)
	{
		/// <summary>Returns all zero-based indexes where the substring occurs in the text, overlapping matches included.</summary>
		/// <param name="subString">The substring to find; it must not be empty.</param>
		/// <param name="ignoreCase">Whether to match case-insensitively.</param>
		/// <exception cref="ArgumentException">Thrown when the substring is empty.</exception>
		public List<int> AllIndexesOf(string subString, bool ignoreCase = false)
		{
			ArgumentNullException.ThrowIfNull(subString);

			if (subString.Length == 0)
			{
				throw new ArgumentException(
					"The substring to find must not be empty.",
					nameof(subString)
				);
			}

			List<int> result = [];

			if (text.IsNullOrEmpty())
			{
				return result;
			}

			int index = 0;

			StringComparison stringComparison = ignoreCase
				? StringComparison.OrdinalIgnoreCase
				: StringComparison.Ordinal;

			while ((index = text.IndexOf(subString, index, stringComparison)) != -1)
			{
				result.Add(index);
				index++;
			}

			return result;
		}

		/// <summary>
		/// Returns the text with its first letter in title case using the invariant culture, so <c>ǆ</c> becomes
		/// <c>ǅ</c>. Only the first code point changes, so combining marks stay attached.
		/// </summary>
		public string Capitalize()
		{
			if (text.IsNullOrEmpty())
			{
				return string.Empty;
			}

			Rune first = Rune.GetRuneAt(text, 0);

			return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(first.ToString())
				+ text[first.Utf16SequenceLength..];
		}

		/// <summary>Returns the text with the value appended.</summary>
		/// <param name="value">The value to append.</param>
		public string Suffix(string value) => $"{text}{value}";

		/// <summary>Returns the value with the text appended.</summary>
		/// <param name="value">The value to prepend.</param>
		public string Prefix(string value) => $"{value}{text}";

		/// <summary>Returns the index just before the first boundary character at or after the start index.</summary>
		/// <param name="startIndex">The index to start scanning at.</param>
		/// <param name="boundaryCharacters">Additional characters that end a word.</param>
		/// <returns>The end boundary index, or <c>-1</c> when the start index is invalid.</returns>
		public int GetEndBoundary(int startIndex, HashSet<char> boundaryCharacters)
		{
			bool isInvalid =
				startIndex >= text.Length
				|| startIndex < 0
				|| char.IsWhiteSpace(text[startIndex])
				|| boundaryCharacters.Contains(text[startIndex]);

			if (isInvalid)
			{
				return -1;
			}

			for (int i = startIndex; i < text.Length; i++)
			{
				char character = text[i];

				if (char.IsWhiteSpace(character) || boundaryCharacters.Contains(character))
				{
					return i - 1;
				}
			}

			return text.Length - 1;
		}

		/// <summary>Returns the index just before the first white space at or after the start index.</summary>
		/// <param name="startIndex">The index to start scanning at.</param>
		public int GetEndBoundary(int startIndex) => text.GetEndBoundary(startIndex, []);

		/// <summary>Detects the newline style used in the text.</summary>
		public NewLineCharacter GetNewLineType()
		{
			ArgumentNullException.ThrowIfNull(text);

			ReadOnlySpan<char> span = text.AsSpan();
			bool hasLineFeed = false;
			bool hasCarriageReturn = false;
			bool hasCarriageReturnLineFeed = false;

			for (int i = 0; i < span.Length; i++)
			{
				switch (span[i])
				{
					case '\n':
						hasLineFeed = true;
						break;

					case '\r' when i + 1 < span.Length && span[i + 1] == '\n':
						hasCarriageReturnLineFeed = true;
						i++;
						break;

					case '\r':
						hasCarriageReturn = true;
						break;
				}
			}

			int distinctTypes =
				(hasLineFeed ? 1 : 0)
				+ (hasCarriageReturn ? 1 : 0)
				+ (hasCarriageReturnLineFeed ? 1 : 0);

			if (distinctTypes > 1)
			{
				return NewLineCharacter.Mixed;
			}

			if (hasCarriageReturnLineFeed)
			{
				return NewLineCharacter.CarriageReturnLineFeed;
			}

			if (hasLineFeed)
			{
				return NewLineCharacter.LineFeed;
			}

			if (hasCarriageReturn)
			{
				return NewLineCharacter.CarriageReturn;
			}

			return NewLineCharacter.None;
		}

		/// <summary>Removes all occurrences of the given characters.</summary>
		/// <param name="charsToRemove">The characters to remove.</param>
		public string Remove(char[] charsToRemove)
		{
			StringBuilder sb = new(text);

			foreach (char c in charsToRemove)
			{
				sb.Replace(c.ToString(), string.Empty);
			}

			return sb.ToString();
		}

		/// <summary>Removes all occurrences of the given substring.</summary>
		/// <param name="textToRemove">The substring to remove.</param>
		public string Remove(string textToRemove) =>
			text.Replace(textToRemove, string.Empty, StringComparison.Ordinal);

		/// <summary>Returns the index just after the last boundary character at or before the start index.</summary>
		/// <param name="startIndex">The index to start scanning at.</param>
		/// <param name="boundaryCharacters">Additional characters that end a word.</param>
		/// <returns>The start boundary index, or <c>-1</c> when the start index is invalid.</returns>
		public int GetStartBoundary(int startIndex, HashSet<char> boundaryCharacters)
		{
			bool isInvalid =
				startIndex >= text.Length
				|| startIndex < 0
				|| char.IsWhiteSpace(text[startIndex])
				|| boundaryCharacters.Contains(text[startIndex]);

			if (isInvalid)
			{
				return -1;
			}

			for (int i = startIndex; i >= 0; i--)
			{
				char character = text[i];

				if (char.IsWhiteSpace(character) || boundaryCharacters.Contains(character))
				{
					return i + 1;
				}
			}

			return 0;
		}

		/// <summary>Returns the index just after the last white space at or before the start index.</summary>
		/// <param name="startIndex">The index to start scanning at.</param>
		public int GetStartBoundary(int startIndex) => text.GetStartBoundary(startIndex, []);

		/// <summary>
		/// Whether the text has at least one letter or digit and nothing else apart from the combining marks that
		/// belong to letters. The empty text is not alphanumeric.
		/// </summary>
		public bool IsAlphanumeric() =>
			text.EnumerateRunes().Any(Rune.IsLetterOrDigit)
			&& text.EnumerateRunes()
				.All(rune => Rune.IsLetterOrDigit(rune) || IsCombiningMark(rune));

		/// <summary>Collapses consecutive repeats of the character into a single occurrence.</summary>
		/// <param name="character">The character to collapse.</param>
		public string RemoveConsecutiveDuplicates(char character)
		{
			ArgumentNullException.ThrowIfNull(text);

			return CollapseRepeats(text, [character]);
		}

		/// <summary>Collapses consecutive repeats of each given character into a single occurrence.</summary>
		/// <param name="characters">The characters to collapse.</param>
		public string RemoveConsecutiveDuplicates(char[] characters)
		{
			ArgumentNullException.ThrowIfNull(text);
			ArgumentNullException.ThrowIfNull(characters);

			return CollapseRepeats(text, characters);
		}

		/// <summary>Returns the number of line endings in the text; <c>\r\n</c>, <c>\n</c> and a lone <c>\r</c> each count once.</summary>
		public int EndLineCount()
		{
			ArgumentNullException.ThrowIfNull(text);

			int count = 0;

			for (int i = 0; i < text.Length; i++)
			{
				bool isLoneCarriageReturn =
					text[i] == '\r' && (i + 1 == text.Length || text[i + 1] != '\n');

				if (text[i] == '\n' || isLoneCarriageReturn)
				{
					count++;
				}
			}

			return count;
		}

		/// <summary>Returns the leftmost user-visible characters (grapheme clusters) of the text, never splitting an emoji or an accented letter.</summary>
		/// <param name="count">The number of characters to take; values below one produce an empty string.</param>
		public string Left(int count = 1)
		{
			if (count <= 0 || text.IsNullOrEmpty())
			{
				return string.Empty;
			}

			if (GraphemeText.IsOneCharPerGrapheme(text))
			{
				return count >= text.Length ? text : text[..count];
			}

			int[] starts = StringInfo.ParseCombiningCharacters(text);

			return count >= starts.Length ? text : text[..starts[count]];
		}

		/// <summary>Escapes the text for use in a regular expression pattern.</summary>
		public string RegexEscape() => Regex.Escape(text);

		/// <summary>Replaces regular expression matches in the text.</summary>
		/// <param name="pattern">The regular expression pattern.</param>
		/// <param name="replacement">The replacement text.</param>
		public string RegexReplace(string pattern, string replacement) =>
			Regex.Replace(text, pattern, replacement);

		/// <summary>Replaces regular expression matches in the text using the given options.</summary>
		/// <param name="pattern">The regular expression pattern.</param>
		/// <param name="replacement">The replacement text.</param>
		/// <param name="options">The regular expression options.</param>
		public string RegexReplace(string pattern, string replacement, RegexOptions options) =>
			Regex.Replace(text, pattern, replacement, options);

		/// <summary>Removes all punctuation and symbol characters from the text.</summary>
		public string RemoveAllPunctuation() =>
			Regex.Replace(text, RegexLibrary.PUNCTUATION, string.Empty);

		/// <summary>
		/// Removes diacritical marks (accents) from the text. Letters that are not an accented base letter are
		/// mapped by hand: Ø/ø to O/o, Ł/ł to L/l, Đ/đ to D/d, Æ/æ to AE/ae and Œ/œ to OE/oe. ß stays unchanged.
		/// </summary>
		public string RemoveDiacritics()
		{
			string normalizedString = text.Normalize(NormalizationForm.FormD);
			StringBuilder sb = new(text.Length);

			foreach (Rune character in normalizedString.EnumerateRunes())
			{
				if (Rune.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
				{
					continue;
				}

				sb.Append(StrokedLetterReplacement(character) ?? character.ToString());
			}

			return sb.ToString().Normalize(NormalizationForm.FormC);
		}

		/// <summary>Removes user-visible characters (grapheme clusters) from the left, never splitting an emoji or an accented letter, treating a CRLF pair as a single character when requested.</summary>
		/// <param name="count">The number of characters to remove.</param>
		/// <param name="treatNewLineAsSingle">Whether a CRLF pair counts as a single character.</param>
		public string RemoveLeft(int count = 1, bool treatNewLineAsSingle = true)
		{
			ArgumentNullException.ThrowIfNull(text);

			if (count < 1)
			{
				return text;
			}

			return text[TextCuts.LeftCutLength(text, count, treatNewLineAsSingle)..];
		}

		/// <summary>Removes user-visible characters (grapheme clusters) from the right, never splitting an emoji or an accented letter, treating a CRLF pair as a single character when requested.</summary>
		/// <param name="count">The number of characters to remove.</param>
		/// <param name="treatNewLineAsSingle">Whether a CRLF pair counts as a single character.</param>
		public string RemoveRight(int count = 1, bool treatNewLineAsSingle = true)
		{
			ArgumentNullException.ThrowIfNull(text);

			if (count < 1)
			{
				return text;
			}

			return text[..^TextCuts.RightCutLength(text, count, treatNewLineAsSingle)];
		}

		/// <summary>Returns the rightmost user-visible characters (grapheme clusters) of the text, never splitting an emoji or an accented letter.</summary>
		/// <param name="count">The number of characters to take; values below one produce an empty string.</param>
		public string Right(int count = 1)
		{
			if (count <= 0 || text.IsNullOrEmpty())
			{
				return string.Empty;
			}

			if (GraphemeText.IsOneCharPerGrapheme(text))
			{
				return count >= text.Length ? text : text[^count..];
			}

			int[] starts = StringInfo.ParseCombiningCharacters(text);

			return count >= starts.Length ? text : text[starts[^count]..];
		}

		/// <summary>
		/// Converts the text to camelCase. Words end at any character that is not a letter or digit, before a capital
		/// that follows a lowercase letter, at the end of an acronym (<c>XMLHttp</c> is <c>XML</c> and <c>Http</c>),
		/// and between letters and digits. The result is culture-invariant; text without a letter or digit gives an
		/// empty string.
		/// </summary>
		public string ToCamelCase()
		{
			List<string> words = CaseWordSplitter.Split(text);

			return words.Count == 0
				? string.Empty
				: words[0].ToLowerInvariant()
					+ string.Concat(words.Skip(1).Select(CapitalizedLower));
		}

		/// <summary>Returns the lines of the text, optionally dropping empty lines.</summary>
		/// <param name="removeEmptyLines">Whether empty lines are dropped.</param>
		public List<string> GetLines(bool removeEmptyLines = true)
		{
			text = text.ReplaceLineEndings(NewLine.LineFeed);

			return text.Split(
					NewLine.LineFeed,
					removeEmptyLines
						? StringSplitOptions.RemoveEmptyEntries
						: StringSplitOptions.None
				)
				.ToList();
		}

		/// <summary>Replaces backslashes with forward slashes.</summary>
		public string ToForwardSlash()
		{
			ArgumentNullException.ThrowIfNull(text);

			return text.Replace('\\', '/');
		}

		/// <summary>Parses the text as an enum member name, returning the default when parsing fails.</summary>
		/// <typeparam name="TEnum">The enum type.</typeparam>
		/// <param name="defaultEnumValue">The value returned when parsing fails.</param>
		/// <param name="ignoreCase">Whether parsing ignores case.</param>
		public TEnum ToEnum<TEnum>(TEnum defaultEnumValue = default, bool ignoreCase = true)
			where TEnum : struct, Enum
		{
			ArgumentNullException.ThrowIfNull(text);

			return Enum.TryParse(text.Trim(), ignoreCase, out TEnum resultEnum)
				? resultEnum
				: defaultEnumValue;
		}

		/// <summary>Converts the text to PascalCase, splitting words the same way as <see cref="ToCamelCase"/>.</summary>
		public string ToPascalCase() =>
			string.Concat(CaseWordSplitter.Split(text).Select(CapitalizedLower));

		/// <summary>Converts the text to snake_case, splitting words the same way as <see cref="ToCamelCase"/>.</summary>
		public string ToSnakeCase() =>
			string.Join('_', CaseWordSplitter.Split(text).Select(word => word.ToLowerInvariant()));

		/// <summary>Splits the text on the given separators using default options.</summary>
		/// <param name="separators">The separator characters; an empty set defaults to space.</param>
		public string[] ContextualSplit(char[] separators) =>
			ContextualSplit(text, separators, new ContextualStringSplitOptions());

		/// <summary>Splits the text on the given separators, optionally splitting acronym and number runs.</summary>
		/// <param name="separators">The separator characters; an empty set defaults to space.</param>
		/// <param name="options">The split options.</param>
		public string[] ContextualSplit(char[] separators, ContextualStringSplitOptions options)
		{
			if (options is { IncludeAcronyms: false, IncludeNumbers: false })
			{
				StringSplitOptions stringSplitOptions = StringSplitOptions.None;

				stringSplitOptions = options.RemoveEmptyEntries
					? stringSplitOptions | StringSplitOptions.RemoveEmptyEntries
					: stringSplitOptions;

				stringSplitOptions = options.TrimEntries
					? stringSplitOptions | StringSplitOptions.TrimEntries
					: stringSplitOptions;

				return text.Split(separators, stringSplitOptions);
			}

			char[] effectiveSeparators = separators.IsNullOrEmpty() ? [' '] : separators;

			return new ContextualSplitter(effectiveSeparators, options).Split(text);
		}

		/// <summary>Returns the longest common subsequence of the two texts, compared by grapheme cluster.</summary>
		/// <param name="otherText">The second text.</param>
		public string LongestCommonSubsequence(string otherText)
		{
			ArgumentNullException.ThrowIfNull(text);
			ArgumentNullException.ThrowIfNull(otherText);

			return Subsequences.Longest(text, otherText);
		}

		/// <summary>Returns the length, in grapheme clusters, of the longest common subsequence of the two texts, using memory proportional to the shorter text.</summary>
		/// <param name="otherText">The second text.</param>
		public int LongestCommonSubsequenceLength(string otherText)
		{
			ArgumentNullException.ThrowIfNull(text);
			ArgumentNullException.ThrowIfNull(otherText);

			return Subsequences.LongestLength(text, otherText);
		}

		/// <summary>Removes the trailing suffix when the text ends with it; otherwise returns the text unchanged.</summary>
		/// <param name="suffix">The suffix to remove.</param>
		public string RemoveSuffix(string suffix) =>
			text.EndsWith(suffix, StringComparison.Ordinal) ? text[..^suffix.Length] : text;

		/// <summary>Removes the leading prefix when present; otherwise returns the text unchanged.</summary>
		/// <param name="prefix">The prefix to remove.</param>
		public string RemovePrefix(string prefix) =>
			text.StartsWith(prefix, StringComparison.Ordinal) ? text[prefix.Length..] : text;

		/// <summary>Returns the text wrapped in the same delimiter on both sides.</summary>
		/// <param name="startDelimiter">The delimiter used on both sides.</param>
		public string SurroundWith(string startDelimiter) =>
			SurroundWith(text, startDelimiter, startDelimiter);

		/// <summary>Returns the text wrapped between the two delimiters.</summary>
		/// <param name="startDelimiter">The leading delimiter.</param>
		/// <param name="endDelimiter">The trailing delimiter.</param>
		public string SurroundWith(string startDelimiter, string endDelimiter) =>
			$"{startDelimiter}{text}{endDelimiter}";

		/// <summary>Parses the text into a value of the given parsable type, using the invariant culture unless a provider is given.</summary>
		/// <typeparam name="T">The parsable type.</typeparam>
		/// <param name="provider">The format provider; the invariant culture when <c>null</c>.</param>
		public T Parse<T>(IFormatProvider? provider = null)
			where T : IParsable<T> => T.Parse(text, provider ?? CultureInfo.InvariantCulture);
	}

	/// <param name="input">The text to search.</param>
	extension(string input)
	{
		/// <summary>Returns the text inside the first pair of curly braces.</summary>
		public string GetTextInCurlyBraces() =>
			Regex.Match(input, BRACES_REGEX_PATTERN).Groups[1].Value;

		/// <summary>
		/// Returns the text inside the first quoted segment: straight double or single quotes, or curly “ ” and ‘ ’.
		/// An apostrophe inside a word (<c>It's</c>, <c>o'clock</c>) is not a quote mark.
		/// </summary>
		public string GetTextInQuotes() => QuoteFinder.FirstQuoted(input);
	}

	/// <summary>Whether the text is <c>null</c> or empty.</summary>
	/// <param name="text">The text to check.</param>
	public static bool IsNullOrEmpty(this string? text) => string.IsNullOrEmpty(text);

	/// <summary>Whether the text is <c>null</c>, empty, or white space.</summary>
	/// <param name="text">The text to check.</param>
	public static bool IsNullOrWhiteSpace(this string? text) => string.IsNullOrWhiteSpace(text);

	/// <param name="str">The text to repeat.</param>
	extension(string str)
	{
		/// <summary>Returns the text repeated the given number of times.</summary>
		/// <param name="count">The number of repetitions; values below one produce an empty string.</param>
		public string Repeat(int count) =>
			count <= 0
				? string.Empty
				: new StringBuilder(str.Length * count).Insert(0, str, count).ToString();
	}

	extension(string text)
	{
		/// <summary>Whether the text has at least one cased letter and no lowercase letters. <c>123</c> and the empty text are not all upper.</summary>
		public bool IsAllUpper =>
			text.EnumerateRunes().Any(rune => Rune.IsUpper(rune) || Rune.IsLower(rune))
			&& !text.EnumerateRunes().Any(Rune.IsLower);

		/// <summary>Whether the text has at least one cased letter and no uppercase letters. <c>123</c> and the empty text are not all lower.</summary>
		public bool IsAllLower =>
			text.EnumerateRunes().Any(rune => Rune.IsUpper(rune) || Rune.IsLower(rune))
			&& !text.EnumerateRunes().Any(Rune.IsUpper);

		/// <summary>The words of the text, with punctuation stripped but hyphens, underscores, and quotes kept.</summary>
		public List<string> Words
		{
			get
			{
				ArgumentNullException.ThrowIfNull(text);

				List<char> modifiedPunctuations = [.. Punctuations];
				modifiedPunctuations.Remove('-');
				modifiedPunctuations.Remove('\'');
				modifiedPunctuations.Remove('_');

				return text.Remove(modifiedPunctuations.ToArray())
					.Split(
						Array.Empty<char>(),
						StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries
					)
					.ToList();
			}
		}

		/// <summary>The index of the last character, or <c>-1</c> for an empty text.</summary>
		public int LastIndex
		{
			get
			{
				ArgumentNullException.ThrowIfNull(text);

				return text.Length - 1;
			}
		}

		/// <summary>
		/// Counts the user-visible characters (grapheme clusters) in the text, excluding end-of-line characters
		/// and any configured exclusions. A <c>\r\n</c> pair is one character, and an emoji or an accented letter
		/// written with a combining mark is one character.
		/// </summary>
		/// <param name="options">Counting options; defaults are used when <c>null</c>.</param>
		public int CountCharacters(TextOptions? options = null)
		{
			ArgumentNullException.ThrowIfNull(text);

			options ??= new TextOptions();

			int count = 0;
			TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(text);

			while (enumerator.MoveNext())
			{
				if (!IsExcluded(enumerator.GetTextElement(), options))
				{
					count++;
				}
			}

			return count;
		}

		/// <summary>
		/// Counts the paragraphs in the text. A paragraph is a run of lines with content; lines that are empty or
		/// hold only white space separate paragraphs, whatever line ending the text uses.
		/// </summary>
		public int CountParagraphs()
		{
			ArgumentNullException.ThrowIfNull(text);

			int count = 0;
			bool inParagraph = false;

			foreach (ReadOnlySpan<char> line in text.AsSpan().EnumerateLines())
			{
				bool isBlank = line.IsWhiteSpace();

				if (!isBlank && !inParagraph)
				{
					count++;
				}

				inParagraph = !isBlank;
			}

			return count;
		}

		/// <summary>Counts the sentences in the text, designed for English input.</summary>
		/// <param name="options">Counting options; defaults are used when <c>null</c>.</param>
		public int CountSentences(TextOptions? options = null)
		{
			ArgumentNullException.ThrowIfNull(text);

			options ??= new TextOptions();

			const StringSplitOptions splitOptions =
				StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries;

			char[] sentenceEndings = ['.', '!', '?'];

			string[] words = text.RegexReplace(RegexLibrary.DOTTED_ABBREVIATION, string.Empty)
				.RemoveConsecutiveDuplicates(['.', '!', '?'])
				.Split(Array.Empty<char>(), splitOptions);

			if (words.Length == 0)
			{
				return 0;
			}

			int sentenceCount = 0;

			for (int i = 0; i < words.Length; i++)
			{
				if (!sentenceEndings.Any(end => words[i].Contains(end, StringComparison.Ordinal)))
				{
					continue;
				}

				bool isNextWordLower =
					options.ExcludeLowerCharacterAfterSentenceEnd
					&& i + 1 < words.Length
					&& char.IsLower(words[i + 1][0]);

				if (isNextWordLower)
				{
					continue;
				}

				sentenceCount++;
			}

			if (!sentenceEndings.Any(end => words.Last().Contains(end, StringComparison.Ordinal)))
			{
				sentenceCount++;
			}

			return sentenceCount;
		}

		/// <summary>Counts the distinct words in the text.</summary>
		/// <param name="options">Counting options; defaults are used when <c>null</c>.</param>
		public int CountUniqueWords(TextOptions? options = null)
		{
			ArgumentNullException.ThrowIfNull(text);

			options ??= new TextOptions();

			return options.CountCaseSensitiveWords
				? text.Words.Distinct().Count()
				: text.ToLowerInvariant().Words.Distinct().Count();
		}

		/// <summary>Counts the words in the text.</summary>
		/// <param name="options">Counting options; defaults are used when <c>null</c>.</param>
		public int CountWords(TextOptions? options = null)
		{
			ArgumentNullException.ThrowIfNull(text);

			options ??= new TextOptions();

			text = Regex.Replace(text, @"[^\w\s-]", string.Empty);
			text = Regex.Replace(text, @"\s+", " ");

			if (!options.CountHyphenatedWordAsSingle)
			{
				text = Regex.Replace(text, "-", " ");
			}

			if (!options.CountNumbers)
			{
				text = Regex.Replace(text, "[0-9]+", string.Empty);
			}

			string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);

			return words.Length;
		}

		/// <summary>Returns a frequency map of the words in the text.</summary>
		/// <param name="options">Counting options; defaults are used when <c>null</c>.</param>
		public Dictionary<string, int> GetWordFrequency(TextOptions? options = null)
		{
			ArgumentNullException.ThrowIfNull(text);

			options ??= new TextOptions();

			string workingText = options.CountCaseSensitiveWords ? text : text.ToLowerInvariant();
			Dictionary<string, int> wordFrequency = [];

			foreach (string rawWord in workingText.Words)
			{
				string word = rawWord.Trim('\'');

				if (!wordFrequency.TryAdd(word, 1))
				{
					wordFrequency[word]++;
				}
			}

			return wordFrequency;
		}

		/// <summary>Whether the text is enclosed between the delimiters described by the options.</summary>
		/// <param name="options">The search options.</param>
		public bool IsBetween(IsBetweenSearchOptions options)
		{
			ArgumentNullException.ThrowIfNull(options);

			return text.IsBetween(
				options.TextToFind,
				options.LeftDelimiter,
				options.RightDelimiter,
				options.StartIndex,
				options.CanBeEscaped,
				options.EscapeChar
			);
		}

		/// <summary>Whether the text is enclosed between the given delimiters, optionally honoring an escape character.</summary>
		/// <param name="textToFind">The text to locate.</param>
		/// <param name="leftDelimiter">The delimiter that must appear before the text.</param>
		/// <param name="rightDelimiter">The delimiter that must appear after the text.</param>
		/// <param name="startIndex">The index at which to start searching.</param>
		/// <param name="canBeEscaped">Whether a delimiter preceded by the escape character does not count.</param>
		/// <param name="escapeChar">The escape character.</param>
		public bool IsBetween(
			string textToFind,
			char leftDelimiter,
			char rightDelimiter,
			int startIndex = 0,
			bool canBeEscaped = false,
			char escapeChar = '\0'
		)
		{
			ArgumentNullException.ThrowIfNull(text);

			if (textToFind.IsNullOrEmpty())
			{
				return false;
			}

			int index = text.IndexOf(textToFind, startIndex, StringComparison.Ordinal);

			if (index == -1)
			{
				return false;
			}

			char escape = canBeEscaped ? escapeChar : '\0';

			return HasOpeningBefore(text, index, leftDelimiter, rightDelimiter, escape)
				&& HasClosingAfter(
					text,
					index + textToFind.Length,
					leftDelimiter,
					rightDelimiter,
					escape
				);
		}
	}

	/// <summary>Tries to parse the text into a value of the given parsable type, using the invariant culture unless a provider is given.</summary>
	/// <typeparam name="T">The parsable type.</typeparam>
	/// <param name="text">The text to parse.</param>
	/// <param name="value">The parsed value on success.</param>
	/// <param name="provider">The format provider; the invariant culture when <c>null</c>.</param>
	public static bool TryParse<T>(
		this string? text,
		[NotNullWhen(true)] out T? value,
		IFormatProvider? provider = null
	)
		where T : IParsable<T> =>
		T.TryParse(text, provider ?? CultureInfo.InvariantCulture, out value);

	private static string CapitalizedLower(string word) => word.ToLowerInvariant().Capitalize();

	private static bool IsCombiningMark(Rune rune) =>
		Rune.GetUnicodeCategory(rune)
			is UnicodeCategory.NonSpacingMark
				or UnicodeCategory.SpacingCombiningMark
				or UnicodeCategory.EnclosingMark;

	private static string? StrokedLetterReplacement(Rune rune) =>
		rune.Value switch
		{
			'Ø' => "O",
			'ø' => "o",
			'Ł' => "L",
			'ł' => "l",
			'Đ' => "D",
			'đ' => "d",
			'Æ' => "AE",
			'æ' => "ae",
			'Œ' => "OE",
			'œ' => "oe",
			_ => null,
		};

	private static string CollapseRepeats(string text, char[] characters)
	{
		StringBuilder sb = new(text.Length);

		foreach (char c in text)
		{
			bool repeatsPrevious = sb.Length > 0 && sb[^1] == c && characters.Contains(c);

			if (!repeatsPrevious)
			{
				sb.Append(c);
			}
		}

		return sb.ToString();
	}

	private static bool IsExcluded(string textElement, TextOptions options)
	{
		bool isExcludedCharacter =
			textElement.Length == 1 && options.CharactersToExclude.Contains(textElement[0]);

		bool isEndLine = options.ExcludeEndLineCharacters && textElement is "\r\n" or "\n" or "\r";

		return isExcludedCharacter || isEndLine;
	}

	private static bool IsEscaped(string text, int index, char escapeChar)
	{
		if (escapeChar == '\0')
		{
			return false;
		}

		int escapes = 0;

		while (index - escapes - 1 >= 0 && text[index - escapes - 1] == escapeChar)
		{
			escapes++;
		}

		return escapes % 2 == 1;
	}

	private static bool HasOpeningBefore(
		string text,
		int index,
		char left,
		char right,
		char escapeChar
	)
	{
		int depth = 0;

		for (int i = index - 1; i >= 0; i--)
		{
			if (IsEscaped(text, i, escapeChar))
			{
				continue;
			}

			if (text[i] == left && (left == right || depth == 0))
			{
				return true;
			}

			if (text[i] == left)
			{
				depth--;
			}
			else if (text[i] == right)
			{
				depth++;
			}
		}

		return false;
	}

	private static bool HasClosingAfter(
		string text,
		int index,
		char left,
		char right,
		char escapeChar
	)
	{
		int depth = 0;

		for (int i = index; i < text.Length; i++)
		{
			if (IsEscaped(text, i, escapeChar))
			{
				continue;
			}

			if (text[i] == right && (left == right || depth == 0))
			{
				return true;
			}

			if (text[i] == right)
			{
				depth--;
			}
			else if (text[i] == left)
			{
				depth++;
			}
		}

		return false;
	}
}
