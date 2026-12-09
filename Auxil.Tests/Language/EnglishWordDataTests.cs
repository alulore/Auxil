using Auxil.Language.Generated;

namespace Auxil.Tests.Language;

/// <summary>The English word lists are loaded from data/language/en into the generated class.</summary>
public sealed class EnglishWordDataTests
{
	[Fact]
	public void IrregularPlurals_HoldTheDataFile()
	{
		EnglishWords.IrregularPlurals["child"].ShouldBe("children");
		EnglishWords.IrregularPlurals.Count.ShouldBeGreaterThan(50);
	}

	[Fact]
	public void CompoundSuffixes_AreLongestFirst() =>
		EnglishWords.CompoundSuffixes.ShouldBe(
			EnglishWords
				.CompoundSuffixes.OrderByDescending(s => s.Length)
				.ThenBy(s => s, StringComparer.Ordinal)
		);

	[Theory]
	[InlineData("a")]
	[InlineData("the")]
	[InlineData("of")]
	[InlineData("via")]
	[InlineData("with")]
	[InlineData("than")]
	public void TitleMinorWords_HoldTheAgreedList(string word) =>
		EnglishWords.TitleMinorWords.ShouldContain(word);

	[Fact]
	public void VerbThirdPerson_HoldsTheIrregularVerbs() =>
		EnglishWords.VerbThirdPerson.ShouldBe(
			new Dictionary<string, string>
			{
				["be"] = "is",
				["do"] = "does",
				["go"] = "goes",
				["have"] = "has",
				["quiz"] = "quizzes",
			}
		);

	[Fact]
	public void TitleMinorWords_LeaveOutUp() => EnglishWords.TitleMinorWords.ShouldNotContain("up");
}
