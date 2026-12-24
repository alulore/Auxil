using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>German third-person possessives in the nominative.</summary>
public sealed class GermanPossessiveTests
{
	private static readonly Noun Wolf = new("Wolf", Gender.Masculine, "Wölfe");
	private static readonly Noun Katze = new("Katze", Gender.Feminine, "Katzen");
	private static readonly Noun Haus = new("Haus", Gender.Neuter, "Häuser");

	private static German German => Languages.German;

	[Fact]
	public void Possessive()
	{
		German.Possessive(German.Pronouns.He, Wolf).ShouldBe("sein Wolf");
		German.Possessive(German.Pronouns.He, Katze).ShouldBe("seine Katze");
		German.Possessive(German.Pronouns.He, Haus).ShouldBe("sein Haus");

		German.Possessive(German.Pronouns.It.ShouldNotBeNull(), Katze).ShouldBe("seine Katze");

		German.Possessive(German.Pronouns.She, Wolf).ShouldBe("ihr Wolf");
		German.Possessive(German.Pronouns.She, Katze).ShouldBe("ihre Katze");
		German.Possessive(German.Pronouns.She, Haus).ShouldBe("ihr Haus");

		German.Possessive(German.Pronouns.They, Wolf).ShouldBe("ihr Wolf");
		German.Possessive(German.Pronouns.They, Katze).ShouldBe("ihre Katze");

		German.Possessive(German.Pronouns.He, Wolf, true).ShouldBe("seine Wölfe");
		German.Possessive(German.Pronouns.She, Haus, true).ShouldBe("ihre Häuser");
		German.Possessive(German.Pronouns.They, Katze, true).ShouldBe("ihre Katzen");

		German
			.Possessive(German.Pronouns.He, new Noun("Wolf", Gender.None, "Wölfe"), true)
			.ShouldBe("seine Wölfe");
		Should.Throw<ArgumentException>(() =>
			German.Possessive(German.Pronouns.He, new Noun("Wolf", Gender.Masculine), true)
		);
		Should.Throw<ArgumentException>(() =>
			German.Possessive(German.Pronouns.He, new Noun("Wolf"))
		);
		Should
			.Throw<ArgumentException>(() =>
				German.Possessive(
					new PronounForms("x", "x", null, null, "x", Gender.None, false),
					Wolf
				)
			)
			.Message.ShouldContain("owner");
	}
}
