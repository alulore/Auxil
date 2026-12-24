using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>French articles with elision and plurals.</summary>
public sealed class FrenchArticleTests
{
	private static French French => Languages.French;

	[Fact]
	public void WithArticle()
	{
		Cases.Each(
			(string text, Gender gender, bool noElision, string expected) =>
				French.WithArticle(new Noun(text, gender, NoElision: noElision)).ShouldBe(expected),
			[
				("loup", Gender.Masculine, false, "le loup"),
				("maison", Gender.Feminine, false, "la maison"),
				("arbre", Gender.Masculine, false, "l'arbre"),
				("amie", Gender.Feminine, false, "l'amie"),
				("homme", Gender.Masculine, false, "l'homme"),
				("hôtel", Gender.Masculine, false, "l'hôtel"),
				("école", Gender.Feminine, false, "l'école"),
				("Ève", Gender.Feminine, false, "l'Ève"),
				("île", Gender.Feminine, false, "l'île"),
				("œil", Gender.Masculine, false, "l'œil"),
				("œuvre", Gender.Feminine, false, "l'œuvre"),
				("ÉCOLE", Gender.Feminine, false, "l'ÉCOLE"),
				("héros", Gender.Masculine, true, "le héros"),
				("haricot", Gender.Masculine, true, "le haricot"),
				("hache", Gender.Feminine, true, "la hache"),
				("yaourt", Gender.Masculine, false, "le yaourt"),
				("onze", Gender.Masculine, true, "le onze"),
			]
		);

		Cases.Each(
			(string text, Gender gender, string expected) =>
				French.WithArticle(new Noun(text, gender), false).ShouldBe(expected),
			[
				("loup", Gender.Masculine, "un loup"),
				("maison", Gender.Feminine, "une maison"),
				("arbre", Gender.Masculine, "un arbre"),
				("amie", Gender.Feminine, "une amie"),
			]
		);

		Cases.Each(
			(bool definite, string expected) =>
				French.WithArticle(new Noun("loup"), definite, true).ShouldBe(expected),
			[(true, "les loups"), (false, "des loups")]
		);

		French
			.WithArticle(new Noun("œil", Gender.Masculine, "yeux"), true, true)
			.ShouldBe("les yeux");
		French
			.WithArticle(new Noun("bal", Gender.Masculine, "bals"), false, true)
			.ShouldBe("des bals");

		Cases.Each(
			(string text, string expected) =>
				French
					.WithArticle(new Noun(text, Gender.Masculine), false, true)
					.ShouldBe(expected),
			[
				("loup", "des loups"),
				("maison", "des maisons"),
				("cheval", "des chevaux"),
				("journal", "des journaux"),
				("château", "des châteaux"),
				("eau", "des eaux"),
				("feu", "des feux"),
				("bois", "des bois"),
				("prix", "des prix"),
				("nez", "des nez"),
			]
		);

		French.WithArticle(new Noun("cheval", Gender.Masculine, "chevaux")).ShouldBe("le cheval");

		Cases.Each(
			(Gender gender, string message) =>
				Should
					.Throw<ArgumentException>(() => French.WithArticle(new Noun("loup", gender)))
					.Message.ShouldContain(message),
			[(Gender.None, "needs a Gender"), (Gender.Neuter, "no neuter")]
		);

		Should.Throw<ArgumentException>(() => French.WithArticle(new Noun(" ", Gender.Masculine)));
	}
}
