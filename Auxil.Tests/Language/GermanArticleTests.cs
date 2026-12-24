using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>German articles in the nominative.</summary>
public sealed class GermanArticleTests
{
	private static German German => Languages.German;

	[Fact]
	public void WithArticle()
	{
		Cases.Each(
			(string text, Gender gender, string expected) =>
				German.WithArticle(new Noun(text, gender)).ShouldBe(expected),
			[
				("Wolf", Gender.Masculine, "der Wolf"),
				("Katze", Gender.Feminine, "die Katze"),
				("Haus", Gender.Neuter, "das Haus"),
			]
		);

		Cases.Each(
			(string text, Gender gender, string expected) =>
				German.WithArticle(new Noun(text, gender), false).ShouldBe(expected),
			[
				("Wolf", Gender.Masculine, "ein Wolf"),
				("Katze", Gender.Feminine, "eine Katze"),
				("Haus", Gender.Neuter, "ein Haus"),
			]
		);

		Cases.Each(
			(bool definite, string expected) =>
				German
					.WithArticle(new Noun("Wolf", Gender.Masculine, "Wölfe"), definite, true)
					.ShouldBe(expected),
			[(true, "die Wölfe"), (false, "Wölfe")]
		);

		German
			.WithArticle(new Noun("Haus", Gender.None, "Häuser"), true, true)
			.ShouldBe("die Häuser");
		Should
			.Throw<ArgumentException>(() =>
				German.WithArticle(new Noun("Wolf", Gender.Masculine), true, true)
			)
			.Message.ShouldContain("Noun.Plural");
		German.WithArticle(new Noun("Wolf", Gender.Masculine, "Wölfe")).ShouldBe("der Wolf");
		Should
			.Throw<ArgumentException>(() => German.WithArticle(new Noun("Wolf")))
			.Message.ShouldContain("needs a Gender");
		Should.Throw<ArgumentException>(() => German.WithArticle(new Noun("", Gender.Neuter)));
	}
}
