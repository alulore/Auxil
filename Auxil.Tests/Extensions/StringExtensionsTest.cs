using System.Globalization;
using System.Text.RegularExpressions;
using Auxil.Common;
using Auxil.Common.Text;
using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(StringExtensions))]
public sealed class StringExtensionsTest
{
	public static TheoryData<string, string, bool, List<int>> GetAllIndexesOfData =>
		new()
		{
			{ "HeLLoWorld", "L", true, [2, 3, 8] },
			{ "HeLLoWorld", "L", false, [2, 3] },
			{ "HeLLoWorld", "l", false, [8] },
			{ "", "a", false, [] },
			{ "%%Hello%World%%", "%%", false, [0, 13] },
			{ "%%Hello%World%%", "%%", true, [0, 13] },
			{ "aaa", "aa", false, [0, 1] },
		};

	public static TheoryData<
		string,
		char[],
		ContextualStringSplitOptions,
		string[]
	> GetContextualSplitData =>
		new()
		{
			{
				"A normal split.",
				[' '],
				new ContextualStringSplitOptions(),
				["A", "normal", "split."]
			},
			{
				"A normal split, with-dash.",
				[' ', '-'],
				new ContextualStringSplitOptions(),
				["A", "normal", "split,", "with", "dash."]
			},
			{
				"A  normal split.",
				[' '],
				new ContextualStringSplitOptions(),
				["A", "", "normal", "split."]
			},
			{
				"A    normal    split.",
				[' '],
				new ContextualStringSplitOptions { RemoveEmptyEntries = true },
				["A", "normal", "split."]
			},
			{
				"Split with numbers12345",
				[' '],
				new ContextualStringSplitOptions
				{
					RemoveEmptyEntries = true,
					IncludeNumbers = true,
				},
				["Split", "with", "numbers", "12345"]
			},
			{
				"Split with acronymsABCT",
				[' '],
				new ContextualStringSplitOptions
				{
					RemoveEmptyEntries = true,
					IncludeAcronyms = true,
				},
				["Split", "with", "acronyms", "ABCT"]
			},
			{
				"Split with both acronymsABCT123 and numbers123ABC",
				[' '],
				new ContextualStringSplitOptions
				{
					RemoveEmptyEntries = true,
					IncludeAcronyms = true,
					IncludeNumbers = true,
				},
				["Split", "with", "both", "acronyms", "ABCT", "123", "and", "numbers", "123", "ABC"]
			},
			{
				"Split with acronymsABCTand",
				[' '],
				new ContextualStringSplitOptions
				{
					RemoveEmptyEntries = true,
					IncludeAcronyms = true,
				},
				["Split", "with", "acronyms", "ABC", "Tand"]
			},
			{
				"helloABCWorld",
				[' '],
				new ContextualStringSplitOptions { IncludeAcronyms = true },
				["hello", "ABC", "World"]
			},
			{
				"helloAWorld",
				[' '],
				new ContextualStringSplitOptions { IncludeAcronyms = true },
				["hello", "A", "World"]
			},
			{
				"Split with ABC123DEF",
				[' '],
				new ContextualStringSplitOptions { IncludeAcronyms = true },
				["Split", "with", "ABC123DEF"]
			},
		};

	[Theory]
	[MemberData(nameof(GetAllIndexesOfData), MemberType = typeof(StringExtensionsTest))]
	public void AllIndexesOf(
		string text,
		string subString,
		bool ignoreCase,
		IEnumerable<int> expected
	) => text.AllIndexesOf(subString, ignoreCase).ShouldBeEquivalentTo(expected);

	[Theory]
	[InlineData("aaa")]
	[InlineData("")]
	[InlineData(" ")]
	public void AllIndexesOf_ThrowsForEmptySubstring(string text)
	{
		ArgumentException exception = Should.Throw<ArgumentException>(() => text.AllIndexesOf(""));

		exception.Message.ShouldContain("must not be empty");
		exception.ParamName.ShouldBe("subString");
	}

	[Fact]
	public void ContextualSplit_WithoutOptions() =>
		"A normal split.".ContextualSplit([' ']).ShouldBe(["A", "normal", "split."]);

	[Fact]
	public void ContextualSplit_TrimsEntries() =>
		"  A normal  split.  "
			.ContextualSplit(
				[' '],
				new ContextualStringSplitOptions { RemoveEmptyEntries = true, TrimEntries = true }
			)
			.ShouldBe(["A", "normal", "split."]);

	[Fact]
	public void ContextualSplit_DefaultsSeparatorsToSpaceWhenEmpty() =>
		"A B CD"
			.ContextualSplit([], new ContextualStringSplitOptions { IncludeAcronyms = true })
			.ShouldBe(["A", "B", "CD"]);

	[Theory]
	[MemberData(nameof(GetContextualSplitData), MemberType = typeof(StringExtensionsTest))]
	public void ContextualSplit(
		string text,
		char[] separators,
		ContextualStringSplitOptions options,
		string[] expected
	) => text.ContextualSplit(separators, options).ShouldBe(expected);

	[Theory]
	[InlineData("hello", "Hello")]
	[InlineData("5times", "5times")]
	[InlineData("test this", "Test this")]
	[InlineData("", "")]
	[InlineData("t", "T")]
	[InlineData("éclair", "Éclair")]
	[InlineData("ǆemal", "ǅemal")]
	[InlineData("Ǆemal", "ǅemal")]
	[InlineData("ǉubav", "ǈubav")]
	[InlineData("éclair", "Éclair")]
	[InlineData("\U00010428x", "\U00010400x")]
	[InlineData("\U0001D41Ax", "\U0001D41Ax")]
	[InlineData("\U0001F642a", "\U0001F642a")]
	[InlineData("   ", "   ")]
	public void Capitalize(string text, string expected) => text.Capitalize().ShouldBe(expected);

	[Fact]
	public void Capitalize_IsCultureInvariant() => CultureScope.Run("tr-TR", () =>
		{
			"istanbul".Capitalize().ShouldBe("Istanbul");
			"hello".Capitalize().ShouldBe("Hello");
		});

	[Theory]
	[InlineData("HELLO", true)]
	[InlineData("Hello", false)]
	[InlineData("HELLO1", true)]
	[InlineData("HELLO WORLD", true)]
	[InlineData("ÉCLAIR", true)]
	[InlineData("\U00010400", true)]
	[InlineData("\U00010428", false)]
	[InlineData("123", false)]
	[InlineData("", false)]
	[InlineData("   ", false)]
	[InlineData("!?", false)]
	[InlineData("1a", false)]
	[InlineData("1A", true)]
	public void IsAllUpper(string text, bool expected) => text.IsAllUpper.ShouldBe(expected);

	[Theory]
	[InlineData("hello", true)]
	[InlineData("Hello", false)]
	[InlineData("hello1", true)]
	[InlineData("hello world", true)]
	[InlineData("éclair", true)]
	[InlineData("\U00010428", true)]
	[InlineData("\U00010400", false)]
	[InlineData("123", false)]
	[InlineData("", false)]
	[InlineData("   ", false)]
	[InlineData("!?", false)]
	[InlineData("1A", false)]
	[InlineData("1a", true)]
	public void IsAllLower(string text, bool expected) => text.IsAllLower.ShouldBe(expected);

	[Fact]
	public void IsAllUpperLower_AreCultureInvariant() => CultureScope.Run("tr-TR", () =>
		{
			"HELLO".IsAllUpper.ShouldBeTrue();
			"istanbul".IsAllUpper.ShouldBeFalse();
			"istanbul".IsAllLower.ShouldBeTrue();
			"HELLO".IsAllLower.ShouldBeFalse();
		});

	[Theory]
	[InlineData("Alpha", VersionDevelopmentStage.Alpha)]
	[InlineData("alpha", VersionDevelopmentStage.Alpha)]
	[InlineData("ALPHA", VersionDevelopmentStage.Alpha)]
	[InlineData("  Beta  ", VersionDevelopmentStage.Beta)]
	[InlineData("", VersionDevelopmentStage.None)]
	[InlineData("Invalid", VersionDevelopmentStage.None)]
	public void ToEnum_ParsesByName(string text, VersionDevelopmentStage expected) =>
		text.ToEnum<VersionDevelopmentStage>().ShouldBe(expected);

	[Theory]
	[InlineData("ALPHA", true, VersionDevelopmentStage.Alpha)]
	[InlineData("ALPHA", false, VersionDevelopmentStage.None)]
	public void ToEnum_RespectsIgnoreCase(
		string text,
		bool ignoreCase,
		VersionDevelopmentStage expected
	) => text.ToEnum<VersionDevelopmentStage>(ignoreCase: ignoreCase).ShouldBe(expected);

	[Fact]
	public void ToEnum_UsesDefaultWhenParseFails() =>
		"not-an-enum".ToEnum(VersionDevelopmentStage.Beta).ShouldBe(VersionDevelopmentStage.Beta);

	[Theory]
	[InlineData("hello\nworld", 1)]
	[InlineData("a\nb\nc", 2)]
	[InlineData("\n\n\n", 3)]
	[InlineData("\r\n", 1)]
	[InlineData("no newlines here", 0)]
	[InlineData("", 0)]
	[InlineData("a\rb\rc", 2)]
	[InlineData("a\r\nb", 1)]
	[InlineData("\r", 1)]
	[InlineData("\r\r\n\n", 3)]
	[InlineData("a\n\r", 2)]
	[InlineData("a\r\n\r\nb\nc\rd", 4)]
	public void EndLineCount(string text, int expected) => text.EndLineCount().ShouldBe(expected);

	[Theory]
	[InlineData("hello\n", NewLineCharacter.LineFeed)]
	[InlineData("hello\r\n", NewLineCharacter.CarriageReturnLineFeed)]
	[InlineData("hello\r", NewLineCharacter.CarriageReturn)]
	[InlineData("hello\r\n\n", NewLineCharacter.Mixed)]
	[InlineData("hello\n\r", NewLineCharacter.Mixed)]
	[InlineData("hello\r\r\n", NewLineCharacter.Mixed)]
	[InlineData("hello", NewLineCharacter.None)]
	[InlineData("\n\n", NewLineCharacter.LineFeed)]
	[InlineData("\r\n\r\n", NewLineCharacter.CarriageReturnLineFeed)]
	[InlineData("\r\r", NewLineCharacter.CarriageReturn)]
	[InlineData("\n\r\n", NewLineCharacter.Mixed)]
	public void GetNewLineType(string text, NewLineCharacter expected)
	{
		NewLineCharacter result = text.GetNewLineType();

		result.ShouldBe(expected);
	}

	[Theory]
	[InlineData("hello", 2, true, "llo")]
	[InlineData("hello", 1, true, "ello")]
	[InlineData("hello", 0, true, "hello")]
	[InlineData("hello", 5, true, "")]
	[InlineData("hello", 10, true, "")]
	[InlineData("", 1, true, "")]
	[InlineData("hello\r\nworld", 6, true, "world")]
	[InlineData("hello\r\nworld", 6, false, "\nworld")]
	[InlineData("hello\nworld", 6, true, "world")]
	[InlineData("a\r\nb", 1, true, "\r\nb")]
	[InlineData("a\r\nb", 2, true, "b")]
	[InlineData("\U0001F642\U0001F642", 1, true, "\U0001F642")]
	[InlineData("e\u0301x", 1, true, "x")]
	[InlineData("a\U0001F468\u200D\U0001F469b", 2, true, "b")]
	[InlineData("a\U0001F642b", 2, false, "b")]
	public void RemoveLeft(string text, int count, bool treatNewLineAsSingle, string expected) =>
		text.RemoveLeft(count, treatNewLineAsSingle).ShouldBe(expected);

	[Theory]
	[InlineData("hello", 2, true, "hel")]
	[InlineData("hello", 1, true, "hell")]
	[InlineData("hello", 0, true, "hello")]
	[InlineData("hello", 5, true, "")]
	[InlineData("hello", 10, true, "")]
	[InlineData("", 1, true, "")]
	[InlineData("hello\r\nworld", 6, true, "hello")]
	[InlineData("hello\r\nworld", 6, false, "hello\r")]
	[InlineData("hello\r\nworld", 5, true, "hello\r\n")]
	[InlineData("a\r\nb", 2, true, "a")]
	[InlineData("a\r\nb", 1, true, "a\r\n")]
	[InlineData("\U0001F642\U0001F642", 1, true, "\U0001F642")]
	[InlineData("xe\u0301", 1, true, "x")]
	[InlineData("b\U0001F468\u200D\U0001F469a", 2, true, "b")]
	[InlineData("b\U0001F642a", 2, false, "b")]
	public void RemoveRight(string text, int count, bool treatNewLineAsSingle, string expected) =>
		text.RemoveRight(count, treatNewLineAsSingle).ShouldBe(expected);

	[Theory]
	[InlineData("AGGTAB", "GXTXAYB", "GTAB")]
	[InlineData("XMJYAUZ", "MZJAWXU", "MJAU")]
	[InlineData("hello", "hallo", "hllo")]
	[InlineData("abc", "abc", "abc")]
	[InlineData("abc", "ac", "ac")]
	[InlineData("abc", "xyz", "")]
	[InlineData("", "abc", "")]
	[InlineData("abc", "", "")]
	[InlineData("\U0001F642", "\U0001F643", "")]
	[InlineData("\U0001F642\U0001F642", "\U0001F643\U0001F642", "\U0001F642")]
	[InlineData("é", "e", "")]
	[InlineData("áb", "ab", "b")]
	[InlineData("xáy", "á", "á")]
	public void LongestCommonSubsequence(string text, string otherText, string expected)
	{
		text.LongestCommonSubsequence(otherText).ShouldBe(expected);
		text.LongestCommonSubsequenceLength(otherText)
			.ShouldBe(new StringInfo(expected).LengthInTextElements);
	}

	[Theory]
	[InlineData("path\\to\\file.txt", "path/to/file.txt")]
	[InlineData("no-backslashes", "no-backslashes")]
	[InlineData("", "")]
	public void ToForwardSlash(string text, string expected) =>
		text.ToForwardSlash().ShouldBe(expected);

	[Theory]
	[InlineData("hello", 'l', "helo")]
	[InlineData("aa", 'a', "a")]
	[InlineData("a$$b", '$', "a$b")]
	[InlineData("a\\\\b", '\\', "a\\b")]
	[InlineData("a  b   c", ' ', "a b c")]
	[InlineData("abab", 'a', "abab")]
	[InlineData("aaaa", 'a', "a")]
	[InlineData("a\n\n\nb", '\n', "a\nb")]
	[InlineData("", 'a', "")]
	[InlineData("\U0001F642\U0001F642", 'a', "\U0001F642\U0001F642")]
	public void RemoveConsecutiveDuplicates(string text, char character, string expected) =>
		text.RemoveConsecutiveDuplicates(character).ShouldBe(expected);

	[Fact]
	public void RemoveConsecutiveDuplicates_HandlesLongRuns() =>
		new string('a', 200_000).RemoveConsecutiveDuplicates('a').ShouldBe("a");

	[Theory]
	[InlineData("aa..bb!!", new[] { 'a', '.', '!' }, "a.bb!")]
	[InlineData("aabbaa", new[] { 'a', 'b' }, "aba")]
	[InlineData("aabb", new char[0], "aabb")]
	[InlineData("a  b", new[] { ' ' }, "a b")]
	public void RemoveConsecutiveDuplicates_WithCharacters(
		string text,
		char[] characters,
		string expected
	) => text.RemoveConsecutiveDuplicates(characters).ShouldBe(expected);

	[Theory]
	[InlineData("42", 42)]
	[InlineData("-7", -7)]
	[InlineData("0", 0)]
	public void Parse_Integer(string text, int expected) => text.Parse<int>().ShouldBe(expected);

	[Fact]
	public void Parse_Float() => "3.5".Parse<float>().ShouldBe(3.5f);

	[Fact]
	public void Parse_Boolean()
	{
		"true".Parse<bool>().ShouldBeTrue();
		"false".Parse<bool>().ShouldBeFalse();
	}

	[Fact]
	public void Parse_DateOnly() =>
		"2024-01-15".Parse<DateOnly>().ShouldBe(new DateOnly(2024, 1, 15));

	[Fact]
	public void Parse_ThrowsFormatException() =>
		Should.Throw<FormatException>(() => "not-a-number".Parse<int>());

	[Fact]
	public void Parse_ThrowsOverflowException() =>
		Should.Throw<OverflowException>(() => "99999999999999999999".Parse<int>());

	[Fact]
	public void Parse_DefaultsToInvariantCulture() =>
		CultureScope.Run("tr-TR", () => "1.5".Parse<double>().ShouldBe(1.5));

	[Fact]
	public void Parse_UsesGivenProvider() =>
		"1,5".Parse<double>(new CultureInfo("de-DE")).ShouldBe(1.5);

	[Fact]
	public void TryParse_DefaultsToInvariantCulture() => CultureScope.Run("tr-TR", () =>
		{
			"1.5".TryParse(out double value).ShouldBeTrue();
			value.ShouldBe(1.5);
		});

	[Fact]
	public void TryParse_UsesGivenProvider()
	{
		"1,5".TryParse(out double value, new CultureInfo("de-DE")).ShouldBeTrue();

		value.ShouldBe(1.5);
	}

	[Fact]
	public void TryParse_ReturnsTrueWithValue()
	{
		"42".TryParse(out int value).ShouldBeTrue();
		value.ShouldBe(42);
	}

	[Fact]
	public void TryParse_ReturnsFalseOnInvalidInput()
	{
		"not-a-number".TryParse(out int value).ShouldBeFalse();
		value.ShouldBe(0);
	}

	[Fact]
	public void TryParse_ReturnsFalseOnNull()
	{
		((string?)null).TryParse(out int value).ShouldBeFalse();
		value.ShouldBe(0);
	}

	[Theory]
	[InlineData("hello", "ll", "heo")]
	public void Remove_String(string text, string textToRemove, string expected) =>
		text.Remove(textToRemove).ShouldBe(expected);

	[Theory]
	[InlineData("abcabc", new[] { 'a', 'c' }, "bb")]
	public void Remove_Chars(string text, char[] charsToRemove, string expected) =>
		text.Remove(charsToRemove).ShouldBe(expected);

	[Theory]
	[InlineData("hello", 2, "he")]
	[InlineData("hello", 0, "")]
	[InlineData("hello", 10, "hello")]
	[InlineData("hello", -1, "")]
	[InlineData("", 2, "")]
	[InlineData("\U0001F642\U0001F642", 1, "\U0001F642")]
	[InlineData("\U0001F642\U0001F642", 2, "\U0001F642\U0001F642")]
	[InlineData("a\U0001F642b", 2, "a\U0001F642")]
	[InlineData("éx", 1, "é")]
	[InlineData("éx", 2, "éx")]
	[InlineData("\U0001F468‍\U0001F469‍\U0001F467x", 1, "\U0001F468‍\U0001F469‍\U0001F467")]
	[InlineData("a\r\nb", 2, "a\r\n")]
	public void Left(string text, int count, string expected) =>
		text.Left(count).ShouldBe(expected);

	[Theory]
	[InlineData("hello", 2, "lo")]
	[InlineData("hello", 0, "")]
	[InlineData("hello", 10, "hello")]
	[InlineData("hello", -1, "")]
	[InlineData("", 2, "")]
	[InlineData("\U0001F642\U0001F642", 1, "\U0001F642")]
	[InlineData("\U0001F642\U0001F642", 2, "\U0001F642\U0001F642")]
	[InlineData("a\U0001F642b", 2, "\U0001F642b")]
	[InlineData("xé", 1, "é")]
	[InlineData("xé", 2, "xé")]
	[InlineData("x\U0001F468‍\U0001F469‍\U0001F467", 1, "\U0001F468‍\U0001F469‍\U0001F467")]
	[InlineData("a\r\nb", 2, "\r\nb")]
	public void Right(string text, int count, string expected) =>
		text.Right(count).ShouldBe(expected);

	[Theory]
	[InlineData("abc123", true)]
	[InlineData("abc 123", false)]
	[InlineData("", false)]
	[InlineData("   ", false)]
	[InlineData("!", false)]
	[InlineData("\U0001F642", false)]
	[InlineData("a\U0001F642", false)]
	[InlineData("café", true)]
	[InlineData("́", false)]
	[InlineData("\U0001D400x1", true)]
	[InlineData("abc\n", false)]
	public void IsAlphanumeric(string text, bool expected) =>
		text.IsAlphanumeric().ShouldBe(expected);

	[Theory]
	[InlineData("hello world", 6, 6)]
	[InlineData("hello world", 3, 0)]
	public void GetStartBoundary(string text, int startIndex, int expected) =>
		text.GetStartBoundary(startIndex).ShouldBe(expected);

	[Theory]
	[InlineData("hello world", 6, 10)]
	[InlineData("hello", 0, 4)]
	public void GetEndBoundary(string text, int startIndex, int expected) =>
		text.GetEndBoundary(startIndex).ShouldBe(expected);

	[Theory]
	[InlineData("hello world", -1)]
	[InlineData("hello world", 11)]
	[InlineData("hello world", 5)]
	public void GetEndBoundary_InvalidStartReturnsMinusOne(string text, int startIndex) =>
		text.GetEndBoundary(startIndex).ShouldBe(-1);

	[Fact]
	public void GetEndBoundary_InvalidBoundaryCharacterAtStart() =>
		"hello".GetEndBoundary(0, ['h']).ShouldBe(-1);

	[Theory]
	[InlineData("hello world", -1)]
	[InlineData("hello world", 11)]
	[InlineData("hello world", 5)]
	public void GetStartBoundary_InvalidStartReturnsMinusOne(string text, int startIndex) =>
		text.GetStartBoundary(startIndex).ShouldBe(-1);

	[Fact]
	public void GetStartBoundary_InvalidBoundaryCharacterAtStart() =>
		"hello".GetStartBoundary(0, ['h']).ShouldBe(-1);

	[Theory]
	[InlineData("{hello}", "hello")]
	[InlineData("no braces", "")]
	public void GetTextInCurlyBraces(string text, string expected) =>
		text.GetTextInCurlyBraces().ShouldBe(expected);

	[Theory]
	[InlineData("\"hello\"", "hello")]
	[InlineData("no quotes", "")]
	[InlineData("It's 'here'", "here")]
	[InlineData("don't", "")]
	[InlineData("o'clock", "")]
	[InlineData("5 o'clock 'x'", "x")]
	[InlineData("'don't go' now", "don't go")]
	[InlineData("rock 'n' roll", "n")]
	[InlineData("say \"hi\" now", "hi")]
	[InlineData("it's \"fine\"", "fine")]
	[InlineData("“curly” text", "curly")]
	[InlineData("‘single’ text", "single")]
	[InlineData("it’s ‘quoted’", "quoted")]
	[InlineData("He said “it’s fine”", "it’s fine")]
	[InlineData("the dogs’ bowl", "")]
	[InlineData("\"a\" 'b'", "a")]
	[InlineData("'a' \"b\"", "a")]
	[InlineData("\"\"", "")]
	[InlineData("'unclosed", "")]
	[InlineData("\"unclosed", "")]
	[InlineData("", "")]
	public void GetTextInQuotes(string text, string expected) =>
		text.GetTextInQuotes().ShouldBe(expected);

	[Theory]
	[InlineData("Hello, world!", "Hello world")]
	public void RemoveAllPunctuation(string text, string expected) =>
		text.RemoveAllPunctuation().ShouldBe(expected);

	[Theory]
	[InlineData("café", "cafe")]
	[InlineData("plain", "plain")]
	[InlineData("Øresund Łódź", "Oresund Lodz")]
	[InlineData("øl ł", "ol l")]
	[InlineData("Đồng đ", "Dong d")]
	[InlineData("Æsir æ", "AEsir ae")]
	[InlineData("Œuvre œ", "OEuvre oe")]
	[InlineData("straße", "straße")]
	[InlineData("café", "cafe")]
	[InlineData("", "")]
	[InlineData("\U0001F642", "\U0001F642")]
	public void RemoveDiacritics(string text, string expected) =>
		text.RemoveDiacritics().ShouldBe(expected);

	[Theory]
	[InlineData("ab", 3, "ababab")]
	[InlineData("ab", 0, "")]
	public void Repeat(string text, int count, string expected) =>
		text.Repeat(count).ShouldBe(expected);

	[Fact]
	public void Suffix_AppendsValue() => "hello".Suffix("!").ShouldBe("hello!");

	[Fact]
	public void Prefix_PrependsValue() => "hello".Prefix(">").ShouldBe(">hello");

	[Theory]
	[InlineData("hello", "\"", "\"hello\"")]
	[InlineData("hello", "[", "[hello[")]
	public void SurroundWith_UsesSameDelimiterBothSides(
		string text,
		string delimiter,
		string expected
	) => text.SurroundWith(delimiter).ShouldBe(expected);

	[Theory]
	[InlineData("hello", "[", "]", "[hello]")]
	public void SurroundWith_WithEndDelimiter(
		string text,
		string startDelimiter,
		string endDelimiter,
		string expected
	) => text.SurroundWith(startDelimiter, endDelimiter).ShouldBe(expected);

	[Theory]
	[InlineData("hello world", "hello ", "world")]
	[InlineData("foo.txt.bak", "foo", ".txt.bak")]
	[InlineData("bak.txt.bak", "bak", ".txt.bak")]
	[InlineData("foo.txt.bak", "txt", "foo.txt.bak")]
	[InlineData("foo.txt.bak", "bak", "foo.txt.bak")]
	[InlineData("abab", "ab", "ab")]
	[InlineData("abc", "", "abc")]
	[InlineData("abc", "abc", "")]
	[InlineData("abc", "abcd", "abc")]
	[InlineData("ABC", "ab", "ABC")]
	[InlineData("\U0001F642a", "\U0001F642", "a")]
	public void RemovePrefix(string text, string prefix, string expected) =>
		text.RemovePrefix(prefix).ShouldBe(expected);

	[Theory]
	[InlineData("hello world", "world", "hello ")]
	[InlineData("foo.txt.bak", ".txt", "foo.txt.bak")]
	[InlineData("foo.txt.bak", ".bak", "foo.txt")]
	[InlineData("foo.txt", ".txt", "foo")]
	[InlineData("a.txt.txt", ".txt", "a.txt")]
	[InlineData("abab", "ab", "ab")]
	[InlineData("abc", "", "abc")]
	[InlineData("abc", "abc", "")]
	[InlineData("abc", "xabc", "abc")]
	[InlineData("ABC", "bc", "ABC")]
	[InlineData("a\U0001F642", "\U0001F642", "a")]
	public void RemoveSuffix(string text, string suffix, string expected) =>
		text.RemoveSuffix(suffix).ShouldBe(expected);

	[Fact]
	public void RemoveSuffix_IsOrdinalInTurkishCulture() =>
		CultureScope.Run("tr-TR", () => "FILE".RemoveSuffix("ile").ShouldBe("FILE"));

	[Fact]
	public void GetLines_WithOptions()
	{
		"a\n\nb".GetLines(removeEmptyLines: false).ShouldBe(["a", "", "b"]);
		"a\n\nb".GetLines().ShouldBe(["a", "b"]);
	}

	[Theory]
	[InlineData("a\nb", new[] { "a", "b" })]
	[InlineData("a\n\nb", new[] { "a", "b" })]
	[InlineData("a\n", new[] { "a" })]
	[InlineData("a\r\nb", new[] { "a", "b" })]
	[InlineData("a\rb", new[] { "a", "b" })]
	[InlineData("", new string[0])]
	public void GetLines_RemovesEmptyLines(string text, string[] expected) =>
		text.GetLines().ShouldBe(expected);

	[Fact]
	public void RegexEscape_EscapesMetacharacters() => ".".RegexEscape().ShouldBe(@"\.");

	[Fact]
	public void RegexReplace_ReplacesMatches() =>
		"hello world".RegexReplace("world", "there").ShouldBe("hello there");

	[Fact]
	public void RegexReplace_WithOptions() =>
		"AbC".RegexReplace("b", "x", RegexOptions.IgnoreCase).ShouldBe("AxC");
}
