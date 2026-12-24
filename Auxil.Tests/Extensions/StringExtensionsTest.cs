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

	[Fact]
	public void AllIndexesOf()
	{
		Cases.Each(
			(string text, string subString, bool ignoreCase, IEnumerable<int> expected) =>
				text.AllIndexesOf(subString, ignoreCase).ShouldBeEquivalentTo(expected),
			[.. GetAllIndexesOfData.Select(row => row.Data)]
		);

		Cases.Each(
			(string text) =>
			{
				ArgumentException exception = Should.Throw<ArgumentException>(() =>
					text.AllIndexesOf("")
				);

				exception.Message.ShouldContain("must not be empty");
				exception.ParamName.ShouldBe("subString");
			},
			["aaa", "", " "]
		);
	}

	[Fact]
	public void ContextualSplit()
	{
		"A normal split.".ContextualSplit([' ']).ShouldBe(["A", "normal", "split."]);
		"  A normal  split.  "
			.ContextualSplit(
				[' '],
				new ContextualStringSplitOptions { RemoveEmptyEntries = true, TrimEntries = true }
			)
			.ShouldBe(["A", "normal", "split."]);
		"A B CD"
			.ContextualSplit([], new ContextualStringSplitOptions { IncludeAcronyms = true })
			.ShouldBe(["A", "B", "CD"]);

		Cases.Each(
			(
				string text,
				char[] separators,
				ContextualStringSplitOptions options,
				string[] expected
			) => text.ContextualSplit(separators, options).ShouldBe(expected),
			[.. GetContextualSplitData.Select(row => row.Data)]
		);
	}

	[Fact]
	public void Capitalize()
	{
		Cases.Each(
			(string text, string expected) => text.Capitalize().ShouldBe(expected),
			[
				("hello", "Hello"),
				("5times", "5times"),
				("test this", "Test this"),
				("", ""),
				("t", "T"),
				("éclair", "Éclair"),
				("ǆemal", "ǅemal"),
				("Ǆemal", "ǅemal"),
				("ǉubav", "ǈubav"),
				("éclair", "Éclair"),
				("\U00010428x", "\U00010400x"),
				("\U0001D41Ax", "\U0001D41Ax"),
				("\U0001F642a", "\U0001F642a"),
				("   ", "   "),
			]
		);

		CultureScope.Run("tr-TR", () =>
		{
			"istanbul".Capitalize().ShouldBe("Istanbul");
			"hello".Capitalize().ShouldBe("Hello");
		});
	}

	[Fact]
	public void IsAllUpper() =>
		Cases.Each(
			(string text, bool expected) => text.IsAllUpper.ShouldBe(expected),
			[
				("HELLO", true),
				("Hello", false),
				("HELLO1", true),
				("HELLO WORLD", true),
				("ÉCLAIR", true),
				("\U00010400", true),
				("\U00010428", false),
				("123", false),
				("", false),
				("   ", false),
				("!?", false),
				("1a", false),
				("1A", true),
			]
		);

	[Fact]
	public void IsAllLower() =>
		Cases.Each(
			(string text, bool expected) => text.IsAllLower.ShouldBe(expected),
			[
				("hello", true),
				("Hello", false),
				("hello1", true),
				("hello world", true),
				("éclair", true),
				("\U00010428", true),
				("\U00010400", false),
				("123", false),
				("", false),
				("   ", false),
				("!?", false),
				("1A", false),
				("1a", true),
			]
		);

	[Fact]
	public void IsAllUpperLower_AreCultureInvariant() => CultureScope.Run("tr-TR", () =>
		{
			"HELLO".IsAllUpper.ShouldBeTrue();
			"istanbul".IsAllUpper.ShouldBeFalse();
			"istanbul".IsAllLower.ShouldBeTrue();
			"HELLO".IsAllLower.ShouldBeFalse();
		});

	[Fact]
	public void ToEnum()
	{
		Cases.Each(
			(string text, VersionDevelopmentStage expected) =>
				text.ToEnum<VersionDevelopmentStage>().ShouldBe(expected),
			[
				("Alpha", VersionDevelopmentStage.Alpha),
				("alpha", VersionDevelopmentStage.Alpha),
				("ALPHA", VersionDevelopmentStage.Alpha),
				("  Beta  ", VersionDevelopmentStage.Beta),
				("", VersionDevelopmentStage.None),
				("Invalid", VersionDevelopmentStage.None),
			]
		);

		Cases.Each(
			(string text, bool ignoreCase, VersionDevelopmentStage expected) =>
				text.ToEnum<VersionDevelopmentStage>(ignoreCase: ignoreCase).ShouldBe(expected),
			[
				("ALPHA", true, VersionDevelopmentStage.Alpha),
				("ALPHA", false, VersionDevelopmentStage.None),
			]
		);

		"not-an-enum".ToEnum(VersionDevelopmentStage.Beta).ShouldBe(VersionDevelopmentStage.Beta);
	}

	[Fact]
	public void EndLineCount() =>
		Cases.Each(
			(string text, int expected) => text.EndLineCount().ShouldBe(expected),
			[
				("hello\nworld", 1),
				("a\nb\nc", 2),
				("\n\n\n", 3),
				("\r\n", 1),
				("no newlines here", 0),
				("", 0),
				("a\rb\rc", 2),
				("a\r\nb", 1),
				("\r", 1),
				("\r\r\n\n", 3),
				("a\n\r", 2),
				("a\r\n\r\nb\nc\rd", 4),
			]
		);

	[Fact]
	public void GetNewLineType() =>
		Cases.Each(
			(string text, NewLineCharacter expected) =>
			{
				NewLineCharacter result = text.GetNewLineType();

				result.ShouldBe(expected);
			},
			[
				("hello\n", NewLineCharacter.LineFeed),
				("hello\r\n", NewLineCharacter.CarriageReturnLineFeed),
				("hello\r", NewLineCharacter.CarriageReturn),
				("hello\r\n\n", NewLineCharacter.Mixed),
				("hello\n\r", NewLineCharacter.Mixed),
				("hello\r\r\n", NewLineCharacter.Mixed),
				("hello", NewLineCharacter.None),
				("\n\n", NewLineCharacter.LineFeed),
				("\r\n\r\n", NewLineCharacter.CarriageReturnLineFeed),
				("\r\r", NewLineCharacter.CarriageReturn),
				("\n\r\n", NewLineCharacter.Mixed),
			]
		);

	[Fact]
	public void RemoveLeft() =>
		Cases.Each(
			(string text, int count, bool treatNewLineAsSingle, string expected) =>
				text.RemoveLeft(count, treatNewLineAsSingle).ShouldBe(expected),
			[
				("hello", 2, true, "llo"),
				("hello", 1, true, "ello"),
				("hello", 0, true, "hello"),
				("hello", 5, true, ""),
				("hello", 10, true, ""),
				("", 1, true, ""),
				("hello\r\nworld", 6, true, "world"),
				("hello\r\nworld", 6, false, "\nworld"),
				("hello\nworld", 6, true, "world"),
				("a\r\nb", 1, true, "\r\nb"),
				("a\r\nb", 2, true, "b"),
				("\U0001F642\U0001F642", 1, true, "\U0001F642"),
				("e\u0301x", 1, true, "x"),
				("a\U0001F468\u200D\U0001F469b", 2, true, "b"),
				("a\U0001F642b", 2, false, "b"),
			]
		);

	[Fact]
	public void RemoveRight() =>
		Cases.Each(
			(string text, int count, bool treatNewLineAsSingle, string expected) =>
				text.RemoveRight(count, treatNewLineAsSingle).ShouldBe(expected),
			[
				("hello", 2, true, "hel"),
				("hello", 1, true, "hell"),
				("hello", 0, true, "hello"),
				("hello", 5, true, ""),
				("hello", 10, true, ""),
				("", 1, true, ""),
				("hello\r\nworld", 6, true, "hello"),
				("hello\r\nworld", 6, false, "hello\r"),
				("hello\r\nworld", 5, true, "hello\r\n"),
				("a\r\nb", 2, true, "a"),
				("a\r\nb", 1, true, "a\r\n"),
				("\U0001F642\U0001F642", 1, true, "\U0001F642"),
				("xe\u0301", 1, true, "x"),
				("b\U0001F468\u200D\U0001F469a", 2, true, "b"),
				("b\U0001F642a", 2, false, "b"),
			]
		);

	[Fact]
	public void LongestCommonSubsequence() =>
		Cases.Each(
			(string text, string otherText, string expected) =>
			{
				text.LongestCommonSubsequence(otherText).ShouldBe(expected);
				text.LongestCommonSubsequenceLength(otherText)
					.ShouldBe(new StringInfo(expected).LengthInTextElements);
			},
			[
				("AGGTAB", "GXTXAYB", "GTAB"),
				("XMJYAUZ", "MZJAWXU", "MJAU"),
				("hello", "hallo", "hllo"),
				("abc", "abc", "abc"),
				("abc", "ac", "ac"),
				("abc", "xyz", ""),
				("", "abc", ""),
				("abc", "", ""),
				("\U0001F642", "\U0001F643", ""),
				("\U0001F642\U0001F642", "\U0001F643\U0001F642", "\U0001F642"),
				("é", "e", ""),
				("áb", "ab", "b"),
				("xáy", "á", "á"),
			]
		);

	[Fact]
	public void ToForwardSlash() =>
		Cases.Each(
			(string text, string expected) => text.ToForwardSlash().ShouldBe(expected),
			[
				("path\\to\\file.txt", "path/to/file.txt"),
				("no-backslashes", "no-backslashes"),
				("", ""),
			]
		);

	[Fact]
	public void RemoveConsecutiveDuplicates()
	{
		Cases.Each(
			(string text, char character, string expected) =>
				text.RemoveConsecutiveDuplicates(character).ShouldBe(expected),
			[
				("hello", 'l', "helo"),
				("aa", 'a', "a"),
				("a$$b", '$', "a$b"),
				("a\\\\b", '\\', "a\\b"),
				("a  b   c", ' ', "a b c"),
				("abab", 'a', "abab"),
				("aaaa", 'a', "a"),
				("a\n\n\nb", '\n', "a\nb"),
				("", 'a', ""),
				("\U0001F642\U0001F642", 'a', "\U0001F642\U0001F642"),
			]
		);

		new string('a', 200_000).RemoveConsecutiveDuplicates('a').ShouldBe("a");

		Cases.Each(
			(string text, char[] characters, string expected) =>
				text.RemoveConsecutiveDuplicates(characters).ShouldBe(expected),
			[
				("aa..bb!!", ['a', '.', '!'], "a.bb!"),
				("aabbaa", ['a', 'b'], "aba"),
				("aabb", [], "aabb"),
				("a  b", [' '], "a b"),
			]
		);
	}

	[Fact]
	public void Parse()
	{
		Cases.Each(
			(string text, int expected) => text.Parse<int>().ShouldBe(expected),
			[("42", 42), ("-7", -7), ("0", 0)]
		);

		"3.5".Parse<float>().ShouldBe(3.5f);

		"true".Parse<bool>().ShouldBeTrue();
		"false".Parse<bool>().ShouldBeFalse();

		"2024-01-15".Parse<DateOnly>().ShouldBe(new DateOnly(2024, 1, 15));
		Should.Throw<FormatException>(() => "not-a-number".Parse<int>());
		Should.Throw<OverflowException>(() => "99999999999999999999".Parse<int>());
		CultureScope.Run("tr-TR", () => "1.5".Parse<double>().ShouldBe(1.5));
		"1,5".Parse<double>(new CultureInfo("de-DE")).ShouldBe(1.5);
	}

	[Fact]
	public void TryParse()
	{
		CultureScope.Run("tr-TR", () =>
		{
			"1.5".TryParse(out double value).ShouldBeTrue();
			value.ShouldBe(1.5);
		});

		"1,5".TryParse(out double value2, new CultureInfo("de-DE")).ShouldBeTrue();

		value2.ShouldBe(1.5);

		"42".TryParse(out int value3).ShouldBeTrue();
		value3.ShouldBe(42);

		"not-a-number".TryParse(out int value4).ShouldBeFalse();
		value4.ShouldBe(0);
	}

	[Fact]
	public void TryParse_ReturnsFalseOnNull()
	{
		((string?)null).TryParse(out int value).ShouldBeFalse();
		value.ShouldBe(0);
	}

	[Fact]
	public void Remove()
	{
		"hello".Remove("ll").ShouldBe("heo");
		"abcabc".Remove(['a', 'c']).ShouldBe("bb");
	}

	[Fact]
	public void Left() =>
		Cases.Each(
			(string text, int count, string expected) => text.Left(count).ShouldBe(expected),
			[
				("hello", 2, "he"),
				("hello", 0, ""),
				("hello", 10, "hello"),
				("hello", -1, ""),
				("", 2, ""),
				("\U0001F642\U0001F642", 1, "\U0001F642"),
				("\U0001F642\U0001F642", 2, "\U0001F642\U0001F642"),
				("a\U0001F642b", 2, "a\U0001F642"),
				("éx", 1, "é"),
				("éx", 2, "éx"),
				("\U0001F468‍\U0001F469‍\U0001F467x", 1, "\U0001F468‍\U0001F469‍\U0001F467"),
				("a\r\nb", 2, "a\r\n"),
			]
		);

	[Fact]
	public void Right() =>
		Cases.Each(
			(string text, int count, string expected) => text.Right(count).ShouldBe(expected),
			[
				("hello", 2, "lo"),
				("hello", 0, ""),
				("hello", 10, "hello"),
				("hello", -1, ""),
				("", 2, ""),
				("\U0001F642\U0001F642", 1, "\U0001F642"),
				("\U0001F642\U0001F642", 2, "\U0001F642\U0001F642"),
				("a\U0001F642b", 2, "\U0001F642b"),
				("xé", 1, "é"),
				("xé", 2, "xé"),
				("x\U0001F468‍\U0001F469‍\U0001F467", 1, "\U0001F468‍\U0001F469‍\U0001F467"),
				("a\r\nb", 2, "\r\nb"),
			]
		);

	[Fact]
	public void IsAlphanumeric() =>
		Cases.Each(
			(string text, bool expected) => text.IsAlphanumeric().ShouldBe(expected),
			[
				("abc123", true),
				("abc 123", false),
				("", false),
				("   ", false),
				("!", false),
				("\U0001F642", false),
				("a\U0001F642", false),
				("café", true),
				("́", false),
				("\U0001D400x1", true),
				("abc\n", false),
			]
		);

	[Fact]
	public void GetStartBoundary()
	{
		Cases.Each(
			(string text, int startIndex, int expected) =>
				text.GetStartBoundary(startIndex).ShouldBe(expected),
			[("hello world", 6, 6), ("hello world", 3, 0)]
		);

		Cases.Each(
			(string text, int startIndex) => text.GetStartBoundary(startIndex).ShouldBe(-1),
			[("hello world", -1), ("hello world", 11), ("hello world", 5)]
		);

		"hello".GetStartBoundary(0, ['h']).ShouldBe(-1);
	}

	[Fact]
	public void GetEndBoundary()
	{
		Cases.Each(
			(string text, int startIndex, int expected) =>
				text.GetEndBoundary(startIndex).ShouldBe(expected),
			[("hello world", 6, 10), ("hello", 0, 4)]
		);

		Cases.Each(
			(string text, int startIndex) => text.GetEndBoundary(startIndex).ShouldBe(-1),
			[("hello world", -1), ("hello world", 11), ("hello world", 5)]
		);

		"hello".GetEndBoundary(0, ['h']).ShouldBe(-1);
	}

	[Fact]
	public void GetTextInCurlyBraces() =>
		Cases.Each(
			(string text, string expected) => text.GetTextInCurlyBraces().ShouldBe(expected),
			[("{hello}", "hello"), ("no braces", "")]
		);

	[Fact]
	public void GetTextInQuotes() =>
		Cases.Each(
			(string text, string expected) => text.GetTextInQuotes().ShouldBe(expected),
			[
				("\"hello\"", "hello"),
				("no quotes", ""),
				("It's 'here'", "here"),
				("don't", ""),
				("o'clock", ""),
				("5 o'clock 'x'", "x"),
				("'don't go' now", "don't go"),
				("rock 'n' roll", "n"),
				("say \"hi\" now", "hi"),
				("it's \"fine\"", "fine"),
				("“curly” text", "curly"),
				("‘single’ text", "single"),
				("it’s ‘quoted’", "quoted"),
				("He said “it’s fine”", "it’s fine"),
				("the dogs’ bowl", ""),
				("\"a\" 'b'", "a"),
				("'a' \"b\"", "a"),
				("\"\"", ""),
				("'unclosed", ""),
				("\"unclosed", ""),
				("", ""),
			]
		);

	[Fact]
	public void RemoveAllPunctuation() =>
		"Hello, world!".RemoveAllPunctuation().ShouldBe("Hello world");

	[Fact]
	public void RemoveDiacritics() =>
		Cases.Each(
			(string text, string expected) => text.RemoveDiacritics().ShouldBe(expected),
			[
				("café", "cafe"),
				("plain", "plain"),
				("Øresund Łódź", "Oresund Lodz"),
				("øl ł", "ol l"),
				("Đồng đ", "Dong d"),
				("Æsir æ", "AEsir ae"),
				("Œuvre œ", "OEuvre oe"),
				("straße", "straße"),
				("café", "cafe"),
				("", ""),
				("\U0001F642", "\U0001F642"),
			]
		);

	[Fact]
	public void Repeat() =>
		Cases.Each(
			(string text, int count, string expected) => text.Repeat(count).ShouldBe(expected),
			[("ab", 3, "ababab"), ("ab", 0, "")]
		);

	[Fact]
	public void Suffix_AppendsValue() => "hello".Suffix("!").ShouldBe("hello!");

	[Fact]
	public void Prefix_PrependsValue() => "hello".Prefix(">").ShouldBe(">hello");

	[Fact]
	public void SurroundWith()
	{
		Cases.Each(
			(string text, string delimiter, string expected) =>
				text.SurroundWith(delimiter).ShouldBe(expected),
			[("hello", "\"", "\"hello\""), ("hello", "[", "[hello[")]
		);

		"hello".SurroundWith("[", "]").ShouldBe("[hello]");
	}

	[Fact]
	public void RemovePrefix() =>
		Cases.Each(
			(string text, string prefix, string expected) =>
				text.RemovePrefix(prefix).ShouldBe(expected),
			[
				("hello world", "hello ", "world"),
				("foo.txt.bak", "foo", ".txt.bak"),
				("bak.txt.bak", "bak", ".txt.bak"),
				("foo.txt.bak", "txt", "foo.txt.bak"),
				("foo.txt.bak", "bak", "foo.txt.bak"),
				("abab", "ab", "ab"),
				("abc", "", "abc"),
				("abc", "abc", ""),
				("abc", "abcd", "abc"),
				("ABC", "ab", "ABC"),
				("\U0001F642a", "\U0001F642", "a"),
			]
		);

	[Fact]
	public void RemoveSuffix()
	{
		Cases.Each(
			(string text, string suffix, string expected) =>
				text.RemoveSuffix(suffix).ShouldBe(expected),
			[
				("hello world", "world", "hello "),
				("foo.txt.bak", ".txt", "foo.txt.bak"),
				("foo.txt.bak", ".bak", "foo.txt"),
				("foo.txt", ".txt", "foo"),
				("a.txt.txt", ".txt", "a.txt"),
				("abab", "ab", "ab"),
				("abc", "", "abc"),
				("abc", "abc", ""),
				("abc", "xabc", "abc"),
				("ABC", "bc", "ABC"),
				("a\U0001F642", "\U0001F642", "a"),
			]
		);

		CultureScope.Run("tr-TR", () => "FILE".RemoveSuffix("ile").ShouldBe("FILE"));
	}

	[Fact]
	public void GetLines()
	{
		"a\n\nb".GetLines(removeEmptyLines: false).ShouldBe(["a", "", "b"]);
		"a\n\nb".GetLines().ShouldBe(["a", "b"]);

		Cases.Each(
			(string text, string[] expected) => text.GetLines().ShouldBe(expected),
			[
				("a\nb", ["a", "b"]),
				("a\n\nb", ["a", "b"]),
				("a\n", ["a"]),
				("a\r\nb", ["a", "b"]),
				("a\rb", ["a", "b"]),
				("", []),
			]
		);
	}

	[Fact]
	public void RegexEscape_EscapesMetacharacters() => ".".RegexEscape().ShouldBe(@"\.");

	[Fact]
	public void RegexReplace()
	{
		"hello world".RegexReplace("world", "there").ShouldBe("hello there");
		"AbC".RegexReplace("b", "x", RegexOptions.IgnoreCase).ShouldBe("AxC");
	}
}
