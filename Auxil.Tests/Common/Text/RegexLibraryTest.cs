using System.Text.RegularExpressions;
using Auxil.Common.Text;
using JetBrains.Annotations;

namespace Auxil.Tests.Common.Text;

[TestSubject(typeof(RegexLibrary))]
public sealed class RegexLibraryTest
{
	private static bool Matches(string pattern, string input) => Regex.IsMatch(input, pattern);

	private static bool MatchesFull(string pattern, string input) =>
		Regex.IsMatch(input, $"^(?:{pattern})$");

	[Fact]
	public void AnyLetter() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.ANY_LETTER, input).ShouldBe(expected),
			[("a", true), ("β", true), ("1", false)]
		);

	[Fact]
	public void AnyLowerLetter() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.ANY_LOWER_LETTER, input).ShouldBe(expected),
			[("a", true), ("é", true), ("A", false)]
		);

	[Fact]
	public void AnyUpperLetter() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.ANY_UPPER_LETTER, input).ShouldBe(expected),
			[("A", true), ("É", true), ("a", false)]
		);

	[Fact]
	public void AnyNonLetter() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.ANY_NON_LETTER, input).ShouldBe(expected),
			[("5", true), ("-", true), ("a", false)]
		);

	[Fact]
	public void AnyDigit() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.ANY_DIGIT, input).ShouldBe(expected),
			[("5", true), ("a", false)]
		);

	[Fact]
	public void AnyNonDigit() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.ANY_NON_DIGIT, input).ShouldBe(expected),
			[("a", true), ("5", false)]
		);

	[Fact]
	public void AnyWord() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.ANY_WORD, input).ShouldBe(expected),
			[("a", true), ("5", true), ("_", true), ("-", false)]
		);

	[Fact]
	public void AnyWhiteSpace() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.ANY_WHITE_SPACE, input).ShouldBe(expected),
			[(" ", true), ("\t", true), ("a", false)]
		);

	[Fact]
	public void Integer() =>
		Cases.Each(
			(string input, bool expected) =>
				MatchesFull(RegexLibrary.INTEGER, input).ShouldBe(expected),
			[("42", true), ("-7", true), ("4.2", false), ("abc", false)]
		);

	[Fact]
	public void UnsignedInteger() =>
		Cases.Each(
			(string input, bool expected) =>
				MatchesFull(RegexLibrary.UNSIGNED_INTEGER, input).ShouldBe(expected),
			[("42", true), ("-7", false)]
		);

	[Fact]
	public void Float() =>
		Cases.Each(
			(string input, bool expected) =>
				MatchesFull(RegexLibrary.FLOAT, input).ShouldBe(expected),
			[("3.14", true), ("-2.5", true), ("42", true), ("abc", false)]
		);

	[Fact]
	public void HexColor() =>
		Cases.Each(
			(string input, bool expected) =>
				MatchesFull(RegexLibrary.HEX_COLOR, input).ShouldBe(expected),
			[
				("#fff", true),
				("#aabbcc", true),
				("#FF0000", true),
				("#ggg", false),
				("#aabb", false),
			]
		);

	[Fact]
	public void HexDigit() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.HEX_DIGIT, input).ShouldBe(expected),
			[("a", true), ("F", true), ("9", true), ("g", false)]
		);

	[Fact]
	public void Identifier() =>
		Cases.Each(
			(string input, bool expected) =>
				MatchesFull(RegexLibrary.IDENTIFIER, input).ShouldBe(expected),
			[("_bar", true), ("x1", true), ("1x", false), ("a-b", false)]
		);

	[Fact]
	public void WithinDoubleQuotes() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.WITHIN_DOUBLE_QUOTES, input).ShouldBe(expected),
			[("\"hello\"", true), ("\"a\\\"b\"", true), ("hello", false)]
		);

	[Fact]
	public void WithinSingleQuotes() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.WITHIN_SINGLE_QUOTES, input).ShouldBe(expected),
			[("'hello'", true), ("hello", false)]
		);

	[Fact]
	public void DottedAbbreviation() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.DOTTED_ABBREVIATION, input).ShouldBe(expected),
			[("U.S.A", true), ("U.S.A.", true), ("hello", false)]
		);

	[Fact]
	public void LineBreak() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.LINE_BREAK, input).ShouldBe(expected),
			[("\n", true), ("\r", true), (" ", false)]
		);

	[Fact]
	public void SpaceOrTab() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.SPACE_OR_TAB, input).ShouldBe(expected),
			[(" ", true), ("\t", true), ("\n", false)]
		);

	[Fact]
	public void Tab() =>
		Cases.Each(
			(string input, bool expected) => Matches(RegexLibrary.TAB, input).ShouldBe(expected),
			[("\t", true), (" ", false)]
		);

	[Fact]
	public void Punctuation() =>
		Cases.Each(
			(string input, bool expected) =>
				Matches(RegexLibrary.PUNCTUATION, input).ShouldBe(expected),
			[(",", true), ("+", true), ("a", false)]
		);

	[Fact]
	public void Anchors_AnchorPatterns()
	{
		Regex anchored = new(RegexLibrary.START_OF_STRING + "a" + RegexLibrary.END_OF_STRING);
		Regex absoluteAnchored = new(RegexLibrary.ABSOLUTE_END_OF_STRING);

		anchored.IsMatch("a").ShouldBeTrue();
		anchored.IsMatch("xa").ShouldBeFalse();
		absoluteAnchored.IsMatch("x").ShouldBeTrue();
	}

	[Fact]
	public void Boundary_MatchesWordBoundaries()
	{
		Regex regex = new($"{RegexLibrary.BOUNDARY}word{RegexLibrary.BOUNDARY}");

		regex.IsMatch("a word here").ShouldBeTrue();
		regex.IsMatch("sword").ShouldBeFalse();
	}

	[Fact]
	public void Quantifiers_RepeatThePrecedingCharacter()
	{
		Regex.Match("aaab", $"a{RegexLibrary.ONE_OR_MORE}").Value.ShouldBe("aaa");
		Regex.Match("baa", $"ba{RegexLibrary.ZERO_OR_MORE}").Value.ShouldBe("baa");
		Regex
			.Match("ab", $"ab{RegexLibrary.ZERO_OR_ONE}c{RegexLibrary.ZERO_OR_ONE}")
			.Value.ShouldBe("ab");
	}
}
