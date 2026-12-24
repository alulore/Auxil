using Auxil.Common.Text;
using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(StringExtensions))]
public sealed class TextExtensionsTest
{
	private static IsBetweenSearchOptions Options(
		string textToFind,
		char leftDelimiter,
		char rightDelimiter,
		bool canBeEscaped = false,
		char escapeChar = '\0'
	) =>
		new()
		{
			TextToFind = textToFind,
			LeftDelimiter = leftDelimiter,
			RightDelimiter = rightDelimiter,
			CanBeEscaped = canBeEscaped,
			EscapeChar = escapeChar,
		};

	[Fact]
	public void CountCharacters()
	{
		Cases.Each(
			(string text, int expected) => text.CountCharacters().ShouldBe(expected),
			[
				("hello", 5),
				("hello world", 11),
				("", 0),
				("a\U0001F642", 2),
				("é", 1),
				("\U0001F468‍\U0001F469‍\U0001F467", 1),
				("a\r\nb", 2),
				("a\rb\nc", 3),
			]
		);

		TextOptions options = new() { ExcludeEndLineCharacters = false };

		"a\r\nb".CountCharacters(options).ShouldBe(3);
		"a\U0001F642́".CountCharacters(options).ShouldBe(2);

		"a\nb".CountCharacters().ShouldBe(2);
		"a\nb".CountCharacters(new TextOptions { ExcludeEndLineCharacters = false }).ShouldBe(3);

		TextOptions options2 = new() { CharactersToExclude = ['.', ','] };

		"a.b,c".CountCharacters(options2).ShouldBe(3);
	}

	[Fact]
	public void CountParagraphs() =>
		Cases.Each(
			(string text, int expected) => text.CountParagraphs().ShouldBe(expected),
			[
				("a\n\nb", 2),
				("a\nb", 1),
				("", 0),
				("a\n \nb", 2),
				("   ", 0),
				("\n\n", 0),
				("a\n\r\nb", 2),
				("a\r\n\r\nb", 2),
				("a\r\rb", 2),
				("a\n\n\nb", 2),
				("\n\na\n\n", 1),
				("a\n\t\nb\n\nc", 3),
				("a\r\nb\r\n\r\nc", 2),
				("a\n  \n  \nb", 2),
			]
		);

	[Fact]
	public void LastIndex() =>
		Cases.Each(
			(string text, int expected) => text.LastIndex.ShouldBe(expected),
			[("hello", 4), ("", -1)]
		);

	[Fact]
	public void IsBetween()
	{
		Cases.Each(
			(string overallText, string textToFind, char leftDelimiter, char rightDelimiter) =>
				overallText.IsBetween(textToFind, leftDelimiter, rightDelimiter).ShouldBeTrue(),
			[
				("(abc)", "abc", '(', ')'),
				("x(abc)y", "abc", '(', ')'),
				("[hello world]", "hello world", '[', ']'),
				("x(abc) (def)y", "def", '(', ')'),
				("((a) abc)", "abc", '(', ')'),
				("(x) (abc) (y)", "abc", '(', ')'),
				("\"abc\"", "abc", '"', '"'),
				("(a b c)", "b", '(', ')'),
			]
		);

		Cases.Each(
			(string overallText, string textToFind, char leftDelimiter, char rightDelimiter) =>
				overallText.IsBetween(textToFind, leftDelimiter, rightDelimiter).ShouldBeFalse(),
			[
				("(abc", "abc", '(', ')'),
				("abc)", "abc", '(', ')'),
				("abc", "abc", '(', ')'),
				("x(abc)", "def", '(', ')'),
				("x(abc)", "abc", ')', '('),
				("(x) abc (y)", "abc", '(', ')'),
				("[x] abc [y]", "abc", '[', ']'),
				("(x) abc", "abc", '(', ')'),
				("abc (y)", "abc", '(', ')'),
				("(x))abc", "abc", '(', ')'),
			]
		);

		("\\" + "(abc)")
			.IsBetween("abc", '(', ')', canBeEscaped: true, escapeChar: '\\')
			.ShouldBeFalse();
		"(abc\\)".IsBetween("abc", '(', ')', canBeEscaped: true, escapeChar: '\\').ShouldBeFalse();
		@"\\(abc)".IsBetween("abc", '(', ')', canBeEscaped: true, escapeChar: '\\').ShouldBeTrue();
		@"\\\(abc)"
			.IsBetween("abc", '(', ')', canBeEscaped: true, escapeChar: '\\')
			.ShouldBeFalse();
		@"(a \) abc)"
			.IsBetween("abc", '(', ')', canBeEscaped: true, escapeChar: '\\')
			.ShouldBeTrue();

		("\\" + "(abc)").IsBetween("abc", '(', ')').ShouldBeTrue();
		"(abc\\)".IsBetween("abc", '(', ')').ShouldBeTrue();

		IsBetweenSearchOptions options = new()
		{
			TextToFind = "def",
			LeftDelimiter = '(',
			RightDelimiter = ')',
			StartIndex = 5,
		};

		"(abc) (def)".IsBetween("def", '(', ')', startIndex: 5).ShouldBeTrue();
		"(abc) (def)".IsBetween("abc", '(', ')', startIndex: 5).ShouldBeFalse();
		"(abc) (def)".IsBetween(options).ShouldBeTrue();

		IsBetweenSearchOptions options2 = Options("abc", '(', ')');

		"(abc)".IsBetween(options2).ShouldBeTrue();

		"(abc)".IsBetween("", '(', ')').ShouldBeFalse();
	}
}
