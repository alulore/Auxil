using System.Text.RegularExpressions;
using Auxil.Common.Text;
using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(RegexExtensions))]
public sealed class RegexExtensionsTest
{
	private static readonly Regex NamedGroupRegex = new(@"(?<word>\w+)");

	[Fact]
	public void BetterMatch()
	{
		RegexResult result = NamedGroupRegex.BetterMatch("hello world");

		result.Success.ShouldBeTrue();
		result.StartIndex.ShouldBe(0);
		result.EndIndex.ShouldBe(5);
		result.Pattern.ShouldBe(NamedGroupRegex.ToString());
		result.InputText.ShouldBe("hello world");
		result.GetCompleteMatch().ShouldBe("hello");
		result.GetString("word").ShouldBe("hello");

		RegexResult result2 = NamedGroupRegex.BetterMatch("...");

		result2.Success.ShouldBeFalse();
		result2.GetCompleteMatch().ShouldBe(string.Empty);

		Regex regex = new(@"(?<first>\w+)? (?<second>\w+)");

		RegexResult result3 = regex.BetterMatch(" only");

		result3.GetString("first").ShouldBe(string.Empty);
		result3.GetString("second").ShouldBe("only");
	}

	[Fact]
	public void BetterMatches()
	{
		Regex regex = new(@"\d+");

		List<RegexResult> results = regex.BetterMatches("a1b22c333");

		results.Count.ShouldBe(3);
		results[0].GetCompleteMatch().ShouldBe("1");
		results[1].GetCompleteMatch().ShouldBe("22");
		results[2].GetCompleteMatch().ShouldBe("333");
		results[2].StartIndex.ShouldBe(6);
		results[2].EndIndex.ShouldBe(9);

		Regex regex2 = new(@"\d+");

		regex2.BetterMatches("abc").ShouldBeEmpty();

		Regex regex3 = new("(?<letter>[a-z])");

		List<RegexResult> results2 = regex3.BetterMatches("ab");

		results2[0].GetString("letter").ShouldBe("a");
		results2[1].GetString("letter").ShouldBe("b");
	}
}
