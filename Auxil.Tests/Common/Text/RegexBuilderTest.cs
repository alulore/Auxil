using System.Text.RegularExpressions;
using Auxil.Common.Text;
using JetBrains.Annotations;

namespace Auxil.Tests.Common.Text;

[TestSubject(typeof(RegexBuilder))]
public sealed class RegexBuilderTest
{
	[Fact]
	public void AnyBetween()
	{
		RegexBuilder builder = new RegexBuilder()
			.StartOfString()
			.AnyBetween("cat", "dog")
			.EndOfString();

		builder.IsMatch("cat").ShouldBeTrue();
		builder.IsMatch("dog").ShouldBeTrue();
		builder.IsMatch("bird").ShouldBeFalse();
		builder.IsMatch("cat|dog").ShouldBeFalse();

		RegexBuilder builder2 = new RegexBuilder()
			.StartOfString()
			.AnyBetween("a.b", "c*d")
			.EndOfString();

		builder2.IsMatch("a.b").ShouldBeTrue();
		builder2.IsMatch("axb").ShouldBeFalse();
		builder2.IsMatch("cd").ShouldBeFalse();
	}

	[Fact]
	public void GetRegex()
	{
		RegexBuilder builder = new RegexBuilder().Text("hello");

		Regex caseSensitive = builder.GetRegex();
		caseSensitive.IsMatch("HELLO").ShouldBeFalse();

		builder.SetRegexOptions(RegexOptions.IgnoreCase);

		Regex caseInsensitive = builder.GetRegex();
		caseInsensitive.IsMatch("HELLO").ShouldBeTrue();

		RegexBuilder builder2 = new RegexBuilder().Text("hello");

		Regex first = builder2.GetRegex();
		builder2.Clear().Text("world");

		Regex second = builder2.GetRegex();

		second.IsMatch("world").ShouldBeTrue();
		second.IsMatch("hello").ShouldBeFalse();
		first.ShouldNotBeSameAs(second);

		RegexBuilder builder3 = new RegexBuilder().Text("hello");

		Regex first2 = builder3.GetRegex();
		builder3.SetRegexTimeout(TimeSpan.FromSeconds(3));

		Regex second2 = builder3.GetRegex();

		second2.MatchTimeout.ShouldBe(TimeSpan.FromSeconds(3));
		first2.ShouldNotBeSameAs(second2);
	}

	[Fact]
	public void NonCapture()
	{
		RegexBuilder inner = new RegexBuilder().AnyDigit().OneOrMore();

		RegexBuilder builder = new RegexBuilder().StartOfString().NonCapture(inner).EndOfString();

		builder.GetRegexPattern().ShouldBe(@"\A(?:\d+)\Z");
		builder.IsMatch("123").ShouldBeTrue();
		builder.IsMatch("abc").ShouldBeFalse();

		RegexBuilder builder2 = new RegexBuilder().NonCapture("a.b");

		builder2.GetRegexPattern().ShouldBe(@"(?:a\.b)");
		builder2.IsMatch("a.b").ShouldBeTrue();
		builder2.IsMatch("axb").ShouldBeFalse();

		RegexBuilder builder3 = new RegexBuilder().NonCapture(@"\d+", escape: false);

		builder3.IsMatch("123").ShouldBeTrue();
	}

	[Fact]
	public void IsMatch_ReturnsTrueForMatchingInput()
	{
		RegexBuilder builder = new RegexBuilder().AnyDigit().Exactly(3);

		builder.IsMatch("123").ShouldBeTrue();
		builder.IsMatch("abc").ShouldBeFalse();
	}

	[Fact]
	public void ToString_ReturnsPattern()
	{
		RegexBuilder builder = new RegexBuilder().Text("hello");

		builder.ToString().ShouldBe("hello");
		builder.ToString().ShouldBe(builder.GetRegexPattern());
	}

	[Fact]
	public void CopyConstructor_CopiesPatternAndOptions()
	{
		RegexBuilder original = new RegexBuilder()
			.Text("hello")
			.SetRegexOptions(RegexOptions.IgnoreCase);

		RegexBuilder copy = new(original);

		copy.GetRegexPattern().ShouldBe("hello");
		copy.IsMatch("HELLO").ShouldBeTrue();
	}

	[Fact]
	public void Between()
	{
		RegexBuilder builder = new RegexBuilder()
			.StartOfString()
			.Text("a")
			.Between(2, 4)
			.EndOfString();

		builder.IsMatch("aa").ShouldBeTrue();
		builder.IsMatch("aaaa").ShouldBeTrue();
		builder.IsMatch("a").ShouldBeFalse();
		builder.IsMatch("aaaaa").ShouldBeFalse();

		RegexBuilder builder2 = new();

		Should.Throw<ArgumentOutOfRangeException>(() => builder2.Between(3, 2));
		Should.Throw<ArgumentOutOfRangeException>(() => builder2.Between(-1, 2));
	}

	[Fact]
	public void Boundary_MatchesWordBoundaries()
	{
		RegexBuilder builder = new RegexBuilder().Boundary().Text("word").Boundary();

		builder.IsMatch("a word here").ShouldBeTrue();
		builder.IsMatch("sword").ShouldBeFalse();
	}

	[Fact]
	public void NonBoundary_MatchesNonWordBoundaries()
	{
		RegexBuilder builder = new RegexBuilder().Text("or").NonBoundary();

		builder.IsMatch("word").ShouldBeTrue();
		builder.IsMatch("or ").ShouldBeFalse();
	}

	[Fact]
	public void Capture()
	{
		RegexBuilder inner = new RegexBuilder().AnyDigit().OneOrMore();

		RegexBuilder builder = new RegexBuilder()
			.StartOfString()
			.Capture("number", inner)
			.EndOfString();

		builder.GetRegexPattern().ShouldBe(@"\A(?<number>\d+)\Z");

		RegexResult result = builder.Match("123");

		result.Success.ShouldBeTrue();
		result.GetString("number").ShouldBe("123");

		RegexBuilder builder2 = new RegexBuilder()
			.StartOfString()
			.Capture("value", "a.b")
			.EndOfString();

		builder2.GetRegexPattern().ShouldBe(@"\A(?<value>a\.b)\Z");
		builder2.IsMatch("a.b").ShouldBeTrue();
		builder2.IsMatch("axb").ShouldBeFalse();

		RegexBuilder builder3 = new RegexBuilder().Capture("digits", @"\d+", escape: false);

		RegexResult result2 = builder3.Match("hello 42");

		result2.GetString("digits").ShouldBe("42");
	}

	[Fact]
	public void Clear_ResetsBuilder()
	{
		RegexBuilder builder = new RegexBuilder().Text("hello");

		builder.Clear();

		builder.GetRegexPattern().ShouldBe(string.Empty);
	}

	[Fact]
	public void CompleteMatch_AnchorsPattern()
	{
		RegexBuilder builder = new RegexBuilder().CompleteMatch().Text("abc");

		builder.IsMatch("abc").ShouldBeTrue();
		builder.IsMatch("xabc").ShouldBeFalse();
	}

	[Fact]
	public void Count_CountsOccurrences()
	{
		RegexBuilder builder = new RegexBuilder().Text("a");

		builder.Count("banana").ShouldBe(3);
	}

	[Fact]
	public void StartOfString_And_EndOfString_AnchorPattern()
	{
		RegexBuilder builder = new RegexBuilder().StartOfString().Text("abc").EndOfString();

		builder.IsMatch("abc").ShouldBeTrue();
		builder.IsMatch("xabc").ShouldBeFalse();
		builder.IsMatch("abcx").ShouldBeFalse();
	}

	[Fact]
	public void AbsoluteEndOfString_AnchorsAtVeryEnd()
	{
		RegexBuilder builder = new RegexBuilder().Text("abc").AbsoluteEndOfString();

		builder.IsMatch("abc").ShouldBeTrue();
		builder.IsMatch("abc\n").ShouldBeFalse();
	}

	[Fact]
	public void Exactly_AppliesExactQuantifier()
	{
		RegexBuilder builder = new RegexBuilder()
			.StartOfString()
			.Text("a")
			.Exactly(3)
			.EndOfString();

		builder.IsMatch("aaa").ShouldBeTrue();
		builder.IsMatch("aa").ShouldBeFalse();
	}

	[Fact]
	public void ExactlyOrMore_AppliesMinimumQuantifier()
	{
		RegexBuilder builder = new RegexBuilder()
			.StartOfString()
			.Text("a")
			.ExactlyOrMore(2)
			.EndOfString();

		builder.IsMatch("aa").ShouldBeTrue();
		builder.IsMatch("aaaa").ShouldBeTrue();
		builder.IsMatch("a").ShouldBeFalse();
	}

	[Fact]
	public void AppliesQuantifier()
	{
		RegexBuilder builder = new RegexBuilder()
			.StartOfString()
			.Text("a")
			.OneOrMore()
			.EndOfString();

		builder.IsMatch("a").ShouldBeTrue();
		builder.IsMatch("aaa").ShouldBeTrue();
		builder.IsMatch("").ShouldBeFalse();

		RegexBuilder builder2 = new RegexBuilder()
			.StartOfString()
			.Text("a")
			.ZeroOrMore()
			.EndOfString();

		builder2.IsMatch("").ShouldBeTrue();
		builder2.IsMatch("aaa").ShouldBeTrue();

		RegexBuilder builder3 = new RegexBuilder()
			.StartOfString()
			.Text("a")
			.ZeroOrOne()
			.EndOfString();

		builder3.IsMatch("").ShouldBeTrue();
		builder3.IsMatch("a").ShouldBeTrue();
		builder3.IsMatch("aa").ShouldBeFalse();
	}

	[Fact]
	public void Library_AppendsPatternVerbatim()
	{
		RegexBuilder builder = new RegexBuilder()
			.StartOfString()
			.Library(RegexLibrary.IDENTIFIER)
			.EndOfString();

		builder.IsMatch("foo_bar").ShouldBeTrue();
		builder.IsMatch("1foo").ShouldBeFalse();
	}

	[Fact]
	public void Text_WithBuilder_EmbedsPatternWithoutAnchors()
	{
		RegexBuilder inner = new RegexBuilder().StartOfString().Text("abc").EndOfString();

		RegexBuilder builder = new RegexBuilder().Text("x").Text(inner).Text("y");

		builder.GetRegexPattern().ShouldBe("xabcy");
		builder.IsMatch("xabcy").ShouldBeTrue();
	}

	[Fact]
	public void Match_ReturnsFirstMatch()
	{
		RegexBuilder builder = new RegexBuilder().Text("a");

		RegexResult result = builder.Match("banana");

		result.Success.ShouldBeTrue();
		result.GetCompleteMatch().ShouldBe("a");
		result.StartIndex.ShouldBe(1);
	}

	[Fact]
	public void Matches()
	{
		RegexBuilder builder = new RegexBuilder().Text("a");

		List<RegexResult> results = builder.Matches("banana");

		results.Count.ShouldBe(3);

		RegexBuilder builder2 = new RegexBuilder().StartOfString().Text("a").EndOfString();

		builder2.Matches("a a a").Count.ShouldBe(3);
		builder2.Match("a a a").Success.ShouldBeFalse();
	}

	[Fact]
	public void Replace_ReplacesOccurrences()
	{
		RegexBuilder builder = new RegexBuilder().Text("a");

		builder.Replace("banana", "o").ShouldBe("bonono");
	}

	[Fact]
	public void SetRegexOptions_AffectsMatching()
	{
		RegexBuilder builder = new RegexBuilder().Text("hello");

		builder.IsMatch("HELLO").ShouldBeFalse();

		builder.SetRegexOptions(RegexOptions.IgnoreCase);

		builder.IsMatch("HELLO").ShouldBeTrue();
	}

	[Fact]
	public void SetRegexTimeout_AppliesTimeoutToRegex()
	{
		RegexBuilder builder = new RegexBuilder().Text("hello");
		TimeSpan timeout = TimeSpan.FromSeconds(5);

		builder.SetRegexTimeout(timeout);

		builder.GetRegex().MatchTimeout.ShouldBe(timeout);
	}
}
