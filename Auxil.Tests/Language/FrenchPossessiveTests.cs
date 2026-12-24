using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>French third-person possessives, chosen by the possessed noun.</summary>
public sealed class FrenchPossessiveTests
{
	private static French French => Languages.French;

	[Fact]
	public void Possessive()
	{
		Cases.Each(
			(string text, Gender gender, bool noElision, string expected) =>
			{
				Noun noun = new(text, gender, NoElision: noElision);
				French.Possessive(French.Pronouns.He, noun).ShouldBe(expected);
				French.Possessive(French.Pronouns.She, noun).ShouldBe(expected);
			},
			[
				("loup", Gender.Masculine, false, "son loup"),
				("maison", Gender.Feminine, false, "sa maison"),
				("arbre", Gender.Masculine, false, "son arbre"),
				("amie", Gender.Feminine, false, "son amie"),
				("école", Gender.Feminine, false, "son école"),
				("homme", Gender.Masculine, false, "son homme"),
				("hache", Gender.Feminine, true, "sa hache"),
				("honte", Gender.Feminine, true, "sa honte"),
				("héros", Gender.Masculine, true, "son héros"),
			]
		);

		French
			.Possessive(French.Pronouns.She, new Noun("loup", Gender.Masculine), true)
			.ShouldBe("ses loups");
		French.Possessive(French.Pronouns.He, new Noun("amie"), true).ShouldBe("ses amies");
		French
			.Possessive(French.Pronouns.He, new Noun("cheval", Gender.Masculine, "chevaux"), true)
			.ShouldBe("ses chevaux");
		French
			.Possessive(
				French.Pronouns.Neutral.ShouldNotBeNull(),
				new Noun("maison", Gender.Feminine)
			)
			.ShouldBe("sa maison");

		Cases.Each(
			(string text, Gender gender, bool plural, string expected) =>
				French
					.Possessive(French.Pronouns.They, new Noun(text, gender), plural)
					.ShouldBe(expected),
			[
				("maison", Gender.Feminine, false, "leur maison"),
				("loup", Gender.Masculine, false, "leur loup"),
				("maison", Gender.Feminine, true, "leurs maisons"),
				("loup", Gender.Masculine, true, "leurs loups"),
			]
		);

		French
			.Possessive(French.Pronouns.TheyFeminine, new Noun("loup", Gender.Masculine))
			.ShouldBe("leur loup");

		Cases.Each(
			(Gender gender) =>
				Should.Throw<ArgumentException>(() =>
					French.Possessive(French.Pronouns.He, new Noun("loup", gender))
				),
			[Gender.None, Gender.Neuter]
		);
	}
}
