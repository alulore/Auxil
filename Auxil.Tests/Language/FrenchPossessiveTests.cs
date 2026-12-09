using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>French third-person possessives, chosen by the possessed noun.</summary>
public sealed class FrenchPossessiveTests
{
	private static French French => Languages.French;

	[Theory]
	[InlineData("loup", Gender.Masculine, false, "son loup")]
	[InlineData("maison", Gender.Feminine, false, "sa maison")]
	[InlineData("arbre", Gender.Masculine, false, "son arbre")]
	[InlineData("amie", Gender.Feminine, false, "son amie")]
	[InlineData("école", Gender.Feminine, false, "son école")]
	[InlineData("homme", Gender.Masculine, false, "son homme")]
	[InlineData("hache", Gender.Feminine, true, "sa hache")]
	[InlineData("honte", Gender.Feminine, true, "sa honte")]
	[InlineData("héros", Gender.Masculine, true, "son héros")]
	public void Possessive_OneOwner_SingularNounTakesSonOrSa(
		string text,
		Gender gender,
		bool noElision,
		string expected
	)
	{
		Noun noun = new(text, gender, NoElision: noElision);
		French.Possessive(French.Pronouns.He, noun).ShouldBe(expected);
		French.Possessive(French.Pronouns.She, noun).ShouldBe(expected);
	}

	[Fact]
	public void Possessive_OneOwner_PluralNounTakesSes() =>
		French
			.Possessive(French.Pronouns.She, new Noun("loup", Gender.Masculine), true)
			.ShouldBe("ses loups");

	[Fact]
	public void Possessive_OneOwner_PluralNounNeedsNoGender() =>
		French.Possessive(French.Pronouns.He, new Noun("amie"), true).ShouldBe("ses amies");

	[Fact]
	public void Possessive_OneOwner_UsesTheGivenPlural() =>
		French
			.Possessive(French.Pronouns.He, new Noun("cheval", Gender.Masculine, "chevaux"), true)
			.ShouldBe("ses chevaux");

	[Fact]
	public void Possessive_NeutralOwner_IsTheSameAsAnyOneOwner() =>
		French
			.Possessive(
				French.Pronouns.Neutral.ShouldNotBeNull(),
				new Noun("maison", Gender.Feminine)
			)
			.ShouldBe("sa maison");

	[Theory]
	[InlineData("maison", Gender.Feminine, false, "leur maison")]
	[InlineData("loup", Gender.Masculine, false, "leur loup")]
	[InlineData("maison", Gender.Feminine, true, "leurs maisons")]
	[InlineData("loup", Gender.Masculine, true, "leurs loups")]
	public void Possessive_PluralOwner_TakesLeurOrLeurs(
		string text,
		Gender gender,
		bool plural,
		string expected
	) => French.Possessive(French.Pronouns.They, new Noun(text, gender), plural).ShouldBe(expected);

	[Fact]
	public void Possessive_FemininePluralOwner_TakesLeur() =>
		French
			.Possessive(French.Pronouns.TheyFeminine, new Noun("loup", Gender.Masculine))
			.ShouldBe("leur loup");

	[Theory]
	[InlineData(Gender.None)]
	[InlineData(Gender.Neuter)]
	public void Possessive_SingularNounNeedsAFrenchGender(Gender gender) =>
		Should.Throw<ArgumentException>(() =>
			French.Possessive(French.Pronouns.He, new Noun("loup", gender))
		);
}
