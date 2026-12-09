using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>French articles with elision and plurals.</summary>
public sealed class FrenchArticleTests
{
	private static French French => Languages.French;

	[Theory]
	[InlineData("loup", Gender.Masculine, false, "le loup")]
	[InlineData("maison", Gender.Feminine, false, "la maison")]
	[InlineData("arbre", Gender.Masculine, false, "l'arbre")]
	[InlineData("amie", Gender.Feminine, false, "l'amie")]
	[InlineData("homme", Gender.Masculine, false, "l'homme")]
	[InlineData("hôtel", Gender.Masculine, false, "l'hôtel")]
	[InlineData("école", Gender.Feminine, false, "l'école")]
	[InlineData("Ève", Gender.Feminine, false, "l'Ève")]
	[InlineData("île", Gender.Feminine, false, "l'île")]
	[InlineData("œil", Gender.Masculine, false, "l'œil")]
	[InlineData("œuvre", Gender.Feminine, false, "l'œuvre")]
	[InlineData("ÉCOLE", Gender.Feminine, false, "l'ÉCOLE")]
	[InlineData("héros", Gender.Masculine, true, "le héros")]
	[InlineData("haricot", Gender.Masculine, true, "le haricot")]
	[InlineData("hache", Gender.Feminine, true, "la hache")]
	[InlineData("yaourt", Gender.Masculine, false, "le yaourt")]
	[InlineData("onze", Gender.Masculine, true, "le onze")]
	public void WithArticle_Definite_ElidesBeforeAVowelOrSilentH(
		string text,
		Gender gender,
		bool noElision,
		string expected
	) => French.WithArticle(new Noun(text, gender, NoElision: noElision)).ShouldBe(expected);

	[Theory]
	[InlineData("loup", Gender.Masculine, "un loup")]
	[InlineData("maison", Gender.Feminine, "une maison")]
	[InlineData("arbre", Gender.Masculine, "un arbre")]
	[InlineData("amie", Gender.Feminine, "une amie")]
	public void WithArticle_Indefinite_NeverElides(string text, Gender gender, string expected) =>
		French.WithArticle(new Noun(text, gender), false).ShouldBe(expected);

	[Theory]
	[InlineData(true, "les loups")]
	[InlineData(false, "des loups")]
	public void WithArticle_Plural_NeedsNoGender(bool definite, string expected) =>
		French.WithArticle(new Noun("loup"), definite, true).ShouldBe(expected);

	[Fact]
	public void WithArticle_Plural_UsesTheGivenPlural() =>
		French
			.WithArticle(new Noun("œil", Gender.Masculine, "yeux"), true, true)
			.ShouldBe("les yeux");

	[Fact]
	public void WithArticle_Plural_PrefersTheGivenPluralToTheFallback() =>
		French
			.WithArticle(new Noun("bal", Gender.Masculine, "bals"), false, true)
			.ShouldBe("des bals");

	[Theory]
	[InlineData("loup", "des loups")]
	[InlineData("maison", "des maisons")]
	[InlineData("cheval", "des chevaux")]
	[InlineData("journal", "des journaux")]
	[InlineData("château", "des châteaux")]
	[InlineData("eau", "des eaux")]
	[InlineData("feu", "des feux")]
	[InlineData("bois", "des bois")]
	[InlineData("prix", "des prix")]
	[InlineData("nez", "des nez")]
	public void WithArticle_Plural_FallsBackToTheRegularRule(string text, string expected) =>
		French.WithArticle(new Noun(text, Gender.Masculine), false, true).ShouldBe(expected);

	[Fact]
	public void WithArticle_ForgetsTheGivenPluralForTheSingular() =>
		French.WithArticle(new Noun("cheval", Gender.Masculine, "chevaux")).ShouldBe("le cheval");

	[Theory]
	[InlineData(Gender.None, "needs a Gender")]
	[InlineData(Gender.Neuter, "no neuter")]
	public void WithArticle_RejectsAGenderFrenchCannotUse(Gender gender, string message) =>
		Should
			.Throw<ArgumentException>(() => French.WithArticle(new Noun("loup", gender)))
			.Message.ShouldContain(message);

	[Fact]
	public void WithArticle_RejectsEmptyText() =>
		Should.Throw<ArgumentException>(() => French.WithArticle(new Noun(" ", Gender.Masculine)));
}
