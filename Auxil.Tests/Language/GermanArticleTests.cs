using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>German articles in the nominative.</summary>
public sealed class GermanArticleTests
{
	private static German German => Languages.German;

	[Theory]
	[InlineData("Wolf", Gender.Masculine, "der Wolf")]
	[InlineData("Katze", Gender.Feminine, "die Katze")]
	[InlineData("Haus", Gender.Neuter, "das Haus")]
	public void WithArticle_Definite(string text, Gender gender, string expected) =>
		German.WithArticle(new Noun(text, gender)).ShouldBe(expected);

	[Theory]
	[InlineData("Wolf", Gender.Masculine, "ein Wolf")]
	[InlineData("Katze", Gender.Feminine, "eine Katze")]
	[InlineData("Haus", Gender.Neuter, "ein Haus")]
	public void WithArticle_Indefinite(string text, Gender gender, string expected) =>
		German.WithArticle(new Noun(text, gender), false).ShouldBe(expected);

	[Theory]
	[InlineData(true, "die Wölfe")]
	[InlineData(false, "Wölfe")]
	public void WithArticle_Plural_UsesTheGivenPlural(bool definite, string expected) =>
		German
			.WithArticle(new Noun("Wolf", Gender.Masculine, "Wölfe"), definite, true)
			.ShouldBe(expected);

	[Fact]
	public void WithArticle_Plural_NeedsNoGender() =>
		German
			.WithArticle(new Noun("Haus", Gender.None, "Häuser"), true, true)
			.ShouldBe("die Häuser");

	[Fact]
	public void WithArticle_Plural_RequiresAPlural() =>
		Should
			.Throw<ArgumentException>(() =>
				German.WithArticle(new Noun("Wolf", Gender.Masculine), true, true)
			)
			.Message.ShouldContain("Noun.Plural");

	[Fact]
	public void WithArticle_Singular_IgnoresTheGivenPlural() =>
		German.WithArticle(new Noun("Wolf", Gender.Masculine, "Wölfe")).ShouldBe("der Wolf");

	[Fact]
	public void WithArticle_Singular_RequiresAGender() =>
		Should
			.Throw<ArgumentException>(() => German.WithArticle(new Noun("Wolf")))
			.Message.ShouldContain("needs a Gender");

	[Fact]
	public void WithArticle_RejectsEmptyText() =>
		Should.Throw<ArgumentException>(() => German.WithArticle(new Noun("", Gender.Neuter)));
}
