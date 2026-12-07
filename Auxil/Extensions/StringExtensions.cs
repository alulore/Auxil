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
	private const string QUOTES_REGEX_PATTERN = "\"([^\"]*)\"|'([^']*)'";
	private static readonly char[] CommonSeparators = [' ', '-', '_'];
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
		/// <summary>Returns all zero-based indexes where the substring occurs in the text.</summary>
		/// <param name="subString">The substring to find.</param>
		/// <param name="ignoreCase">Whether to match case-insensitively.</param>
		public List<int> AllIndexesOf(string subString, bool ignoreCase = false)
		{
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

		/// <summary>Returns the text with the first character uppercased using the invariant culture.</summary>
		public string Capitalize() =>
			text.IsNullOrEmpty() ? string.Empty : char.ToUpperInvariant(text[0]) + text[1..];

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

		/// <summary>Whether the text consists only of letters and digits.</summary>
		public bool IsAlphanumeric() => text.All(char.IsLetterOrDigit);

		/// <summary>Collapses consecutive repeats of the character into a single occurrence.</summary>
		/// <param name="character">The character to collapse.</param>
		public string RemoveConsecutiveDuplicates(char character)
		{
			ArgumentNullException.ThrowIfNull(text);

			string characterString = character.ToString();

			return text.RegexReplace($"{characterString.RegexEscape()}{{2,}}", characterString);
		}

		/// <summary>Collapses consecutive repeats of each given character into a single occurrence.</summary>
		/// <param name="characters">The characters to collapse.</param>
		public string RemoveConsecutiveDuplicates(char[] characters)
		{
			ArgumentNullException.ThrowIfNull(text);
			ArgumentNullException.ThrowIfNull(characters);

			foreach (char character in characters)
			{
				text = text.RemoveConsecutiveDuplicates(character);
			}

			return text;
		}

		/// <summary>Returns the number of line feed characters in the text.</summary>
		public int EndLineCount()
		{
			ArgumentNullException.ThrowIfNull(text);

			return text.AsSpan().Count('\n');
		}

		/// <summary>Returns the leftmost characters of the text.</summary>
		/// <param name="count">The number of characters to take; values below one produce an empty string.</param>
		public string Left(int count = 1)
		{
			if (count <= 0 || text.IsNullOrEmpty())
			{
				return string.Empty;
			}

			return count > text.Length ? text : text[..count];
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

		/// <summary>Removes diacritical marks (accents) from the text.</summary>
		public string RemoveDiacritics()
		{
			string normalizedString = text.Normalize(NormalizationForm.FormD);
			StringBuilder sb = new(text.Length);

			foreach (Rune character in normalizedString.EnumerateRunes())
			{
				UnicodeCategory unicodeCategory = Rune.GetUnicodeCategory(character);

				if (unicodeCategory != UnicodeCategory.NonSpacingMark)
				{
					sb.Append(character);
				}
			}

			return sb.ToString().Normalize(NormalizationForm.FormC);
		}

		/// <summary>Removes characters from the left, treating a CRLF pair as a single character when requested.</summary>
		/// <param name="count">The number of characters to remove.</param>
		/// <param name="treatNewLineAsSingle">Whether a CRLF pair counts as a single character.</param>
		public string RemoveLeft(int count = 1, bool treatNewLineAsSingle = true)
		{
			ArgumentNullException.ThrowIfNull(text);

			if (count < 1)
			{
				return text;
			}

			ReadOnlySpan<char> span = text.AsSpan();
			int index = 0;
			int removed = 0;

			while (index < span.Length && removed < count)
			{
				if (
					treatNewLineAsSingle
					&& span[index] == '\r'
					&& index + 1 < span.Length
					&& span[index + 1] == '\n'
				)
				{
					index += 2;
				}
				else
				{
					index++;
				}

				removed++;
			}

			return span[index..].ToString();
		}

		/// <summary>Removes characters from the right, treating a CRLF pair as a single character when requested.</summary>
		/// <param name="count">The number of characters to remove.</param>
		/// <param name="treatNewLineAsSingle">Whether a CRLF pair counts as a single character.</param>
		public string RemoveRight(int count = 1, bool treatNewLineAsSingle = true)
		{
			ArgumentNullException.ThrowIfNull(text);

			if (count < 1)
			{
				return text;
			}

			ReadOnlySpan<char> span = text.AsSpan();
			int index = span.Length;
			int removed = 0;

			while (index > 0 && removed < count)
			{
				if (
					treatNewLineAsSingle
					&& span[index - 1] == '\n'
					&& index >= 2
					&& span[index - 2] == '\r'
				)
				{
					index -= 2;
				}
				else
				{
					index--;
				}

				removed++;
			}

			return span[..index].ToString();
		}

		/// <summary>Returns the rightmost characters of the text.</summary>
		/// <param name="count">The number of characters to take; values below one produce an empty string.</param>
		public string Right(int count = 1)
		{
			if (count <= 0 || text.IsNullOrEmpty())
			{
				return string.Empty;
			}

			return count > text.Length ? text : text[^count..];
		}

		/// <summary>Converts the text to camelCase.</summary>
		public string ToCamelCase()
		{
			if (text.IsNullOrEmpty())
			{
				return string.Empty;
			}

			ContextualStringSplitOptions options = new()
			{
				IncludeAcronyms = true,
				IncludeNumbers = true,
				RemoveEmptyEntries = true,
				TrimEntries = true,
			};

			string[] words = text.ContextualSplit(CommonSeparators, options);
			string firstWord = words[0].ToLowerInvariant();

			return words[1..]
				.Aggregate(firstWord, (current, word) =>
					$"{current}{word.ToLowerInvariant().Capitalize()}"
				);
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

		/// <summary>Converts the text to PascalCase.</summary>
		public string ToPascalCase()
		{
			if (text.IsNullOrEmpty())
			{
				return string.Empty;
			}

			ContextualStringSplitOptions options = new()
			{
				IncludeAcronyms = true,
				IncludeNumbers = true,
				RemoveEmptyEntries = true,
				TrimEntries = true,
			};

			string[] words = text.ContextualSplit(CommonSeparators, options);

			return words.Aggregate(string.Empty, (current, word) =>
				current + word.ToLowerInvariant().Capitalize()
			);
		}

		/// <summary>Converts the text to snake_case.</summary>
		public string ToSnakeCase()
		{
			if (text.IsNullOrEmpty())
			{
				return string.Empty;
			}

			ContextualStringSplitOptions options = new()
			{
				IncludeAcronyms = true,
				IncludeNumbers = true,
				RemoveEmptyEntries = true,
				TrimEntries = true,
			};

			string[] words = text.ContextualSplit(CommonSeparators, options);

			return words.Aggregate((current, word) => $"{current}_{word}".ToLowerInvariant());
		}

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

		/// <summary>Returns the longest common subsequence of the two texts.</summary>
		/// <param name="otherText">The second text.</param>
		public string LongestCommonSubsequence(string otherText)
		{
			ArgumentNullException.ThrowIfNull(text);
			ArgumentNullException.ThrowIfNull(otherText);

			int[,] lengths = new int[text.Length + 1, otherText.Length + 1];

			for (int i = 1; i <= text.Length; i++)
			{
				for (int j = 1; j <= otherText.Length; j++)
				{
					if (text[i - 1] == otherText[j - 1])
					{
						lengths[i, j] = lengths[i - 1, j - 1] + 1;
					}
					else
					{
						lengths[i, j] = Math.Max(lengths[i - 1, j], lengths[i, j - 1]);
					}
				}
			}

			int indexA = text.Length;
			int indexB = otherText.Length;
			int lcsLength = lengths[text.Length, otherText.Length];
			char[] lcsCharacters = new char[lcsLength];
			int writeIndex = lcsLength - 1;

			while (indexA > 0 && indexB > 0)
			{
				if (text[indexA - 1] == otherText[indexB - 1])
				{
					lcsCharacters[writeIndex--] = text[indexA - 1];
					indexA--;
					indexB--;
				}
				else if (lengths[indexA - 1, indexB] > lengths[indexA, indexB - 1])
				{
					indexA--;
				}
				else
				{
					indexB--;
				}
			}

			return new string(lcsCharacters);
		}

		/// <summary>Removes the trailing suffix when present; otherwise returns the text unchanged.</summary>
		/// <param name="suffix">The suffix to remove.</param>
		public string RemoveSuffix(string suffix)
		{
			int length = text.LastIndexOf(suffix, StringComparison.Ordinal);
			return length < 0 ? text : text[..length];
		}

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

		/// <summary>Parses the text into a value of the given parsable type using the current culture.</summary>
		/// <typeparam name="T">The parsable type.</typeparam>
		public T Parse<T>()
			where T : IParsable<T> => T.Parse(text, CultureInfo.CurrentCulture);
	}

	/// <param name="input">The text to search.</param>
	extension(string input)
	{
		/// <summary>Returns the text inside the first pair of curly braces.</summary>
		public string GetTextInCurlyBraces() =>
			Regex.Match(input, BRACES_REGEX_PATTERN).Groups[1].Value;

		/// <summary>Returns the text inside the first quoted segment, double or single quotes.</summary>
		public string GetTextInQuotes() =>
			Regex
				.Match(input, QUOTES_REGEX_PATTERN)
				.Groups.Cast<Group>()
				.Skip(1)
				.FirstOrDefault(g => g.Success)
				?.Value
			?? string.Empty;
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
		/// <summary>Whether the text contains no lowercase letters.</summary>
		public bool IsAllUpper
		{
			get
			{
				foreach (char c in text)
				{
					if (char.IsLower(c))
					{
						return false;
					}
				}

				return true;
			}
		}

		/// <summary>Whether the text contains no uppercase letters.</summary>
		public bool IsAllLower
		{
			get
			{
				foreach (char c in text)
				{
					if (char.IsUpper(c))
					{
						return false;
					}
				}

				return true;
			}
		}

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

		/// <summary>The lines of the text, with empty lines removed.</summary>
		public List<string> Lines
		{
			get
			{
				ArgumentNullException.ThrowIfNull(text);

				return text.ReplaceLineEndings(NewLine.LineFeed)
					.Split(NewLine.LineFeed, StringSplitOptions.RemoveEmptyEntries)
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

		/// <summary>Counts the characters in the text, excluding end-of-line characters and any configured exclusions.</summary>
		/// <param name="options">Counting options; defaults are used when <c>null</c>.</param>
		public int CountCharacters(TextOptions? options = null)
		{
			ArgumentNullException.ThrowIfNull(text);

			options ??= new TextOptions();

			List<string> escapedCharacters = options
				.CharactersToExclude.Select(character => character.ToString().RegexEscape())
				.ToList();

			if (options.ExcludeEndLineCharacters)
			{
				escapedCharacters.Add(
					NewLine.LineFeed,
					NewLine.CarriageReturn,
					NewLine.CarriageReturnLineFeed
				);
			}

			string regexExcludeList = $"({escapedCharacters.Join('|')})";

			return Regex.Replace(text, regexExcludeList, string.Empty).Length;
		}

		/// <summary>Counts the paragraphs in the text, split on double newlines.</summary>
		public int CountParagraphs()
		{
			ArgumentNullException.ThrowIfNull(text);

			string[] paragraphs = text.Split(
				[NewLine.CarriageReturnLineFeed.Repeat(2), NewLine.LineFeed.Repeat(2)],
				StringSplitOptions.RemoveEmptyEntries
			);

			return paragraphs.Length;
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
					&& words[i + 1][0].IsLower();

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

			ReadOnlySpan<char> span = text.AsSpan();
			bool foundLeftDelimiter = false;

			for (int i = index - 1; i >= 0; i--)
			{
				if (span[i] != leftDelimiter)
				{
					continue;
				}

				if (canBeEscaped && i > 0 && span[i - 1] == escapeChar)
				{
					i--;
					continue;
				}

				foundLeftDelimiter = true;
				break;
			}

			if (!foundLeftDelimiter)
			{
				return false;
			}

			for (int i = index + textToFind.Length; i < span.Length; i++)
			{
				if (span[i] != rightDelimiter)
				{
					continue;
				}

				if (canBeEscaped && i > 0 && span[i - 1] == escapeChar)
				{
					continue;
				}

				return true;
			}

			return false;
		}
	}

	/// <summary>Tries to parse the text into a value of the given parsable type using the current culture.</summary>
	/// <typeparam name="T">The parsable type.</typeparam>
	/// <param name="text">The text to parse.</param>
	/// <param name="value">The parsed value on success.</param>
	public static bool TryParse<T>(this string? text, [NotNullWhen(true)] out T? value)
		where T : IParsable<T> => T.TryParse(text, CultureInfo.CurrentCulture, out value);
}
