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
	public void Possessive_MasculineOwner_UsesSein()
	{
		German.Possessive(German.Pronouns.He, Wolf).ShouldBe("sein Wolf");
		German.Possessive(German.Pronouns.He, Katze).ShouldBe("seine Katze");
		German.Possessive(German.Pronouns.He, Haus).ShouldBe("sein Haus");
	}

	[Fact]
	public void Possessive_NeuterOwner_UsesSein() =>
		German.Possessive(German.Pronouns.It.ShouldNotBeNull(), Katze).ShouldBe("seine Katze");

	[Fact]
	public void Possessive_FeminineOwner_UsesIhr()
	{
		German.Possessive(German.Pronouns.She, Wolf).ShouldBe("ihr Wolf");
		German.Possessive(German.Pronouns.She, Katze).ShouldBe("ihre Katze");
		German.Possessive(German.Pronouns.She, Haus).ShouldBe("ihr Haus");
	}

	[Fact]
	public void Possessive_PluralOwner_UsesIhr()
	{
		German.Possessive(German.Pronouns.They, Wolf).ShouldBe("ihr Wolf");
		German.Possessive(German.Pronouns.They, Katze).ShouldBe("ihre Katze");
	}

	[Fact]
	public void Possessive_PluralNoun_TakesTheEndingE()
	{
		German.Possessive(German.Pronouns.He, Wolf, true).ShouldBe("seine Wölfe");
		German.Possessive(German.Pronouns.She, Haus, true).ShouldBe("ihre Häuser");
		German.Possessive(German.Pronouns.They, Katze, true).ShouldBe("ihre Katzen");
	}

	[Fact]
	public void Possessive_PluralNoun_NeedsNoGender() =>
		German
			.Possessive(German.Pronouns.He, new Noun("Wolf", Gender.None, "Wölfe"), true)
			.ShouldBe("seine Wölfe");

	[Fact]
	public void Possessive_PluralNoun_RequiresAPlural() =>
		Should.Throw<ArgumentException>(() =>
			German.Possessive(German.Pronouns.He, new Noun("Wolf", Gender.Masculine), true)
		);

	[Fact]
	public void Possessive_SingularNoun_RequiresAGender() =>
		Should.Throw<ArgumentException>(() =>
			German.Possessive(German.Pronouns.He, new Noun("Wolf"))
		);

	[Fact]
	public void Possessive_OwnerWithoutGenderOrPlural_IsRejected() =>
		Should
			.Throw<ArgumentException>(() =>
				German.Possessive(
					new PronounForms("x", "x", null, null, "x", Gender.None, false),
					Wolf
				)
			)
			.Message.ShouldContain("owner");
}
