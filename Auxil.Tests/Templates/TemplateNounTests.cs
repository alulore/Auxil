using Auxil.Language;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests noun slots: articles, plurals, counts and possessives in every language that has them.</summary>
public sealed class TemplateNounTests
{
	[Theory]
	[InlineData("{noun}", "wolf")]
	[InlineData("{noun.with_article}", "a wolf")]
	[InlineData("{noun.with_definite_article}", "the wolf")]
	[InlineData("{noun.plural}", "wolves")]
	[InlineData("{noun.plural(count)}", "wolves")]
	[InlineData("{noun.plural(1)}", "wolf")]
	[InlineData("{count.count(noun)}", "3 wolves")]
	[InlineData("{count.count_in_words(noun)}", "three wolves")]
	[InlineData("{target.possessive_of(noun)}", "her wolf")]
	[InlineData("{target.possessive_of(noun, count)}", "her wolves")]
	[InlineData("{target.possessive_of(noun, 1)}", "her wolf")]
	[InlineData("{other.possessive_of(noun)}", "his wolf")]
	[InlineData("{count.count(\"wolf\")}", "3 wolves")]
	[InlineData("{noun.with_article.cap}", "A wolf")]
	public void Render_English(string text, string expected) =>
		GrammarKit.Render(text).ShouldBe(expected);

	[Theory]
	[InlineData("{noun.plural(count)}", "wolves", 3)]
	[InlineData("{noun.plural(count)}", "wolf", 1)]
	[InlineData("{count.count(noun)}", "1 wolf", 1)]
	[InlineData("{count.count(noun)}", "0 wolves", 0)]
	[InlineData("{count.count_in_words(noun)}", "no wolves", 0)]
	[InlineData("{count.count_in_words(noun)}", "twenty-one wolves", 21)]
	[InlineData("{count.count(noun)}", "1,000 wolves", 1000)]
	[InlineData("{count.count(noun)}", "2.5 wolves", 2.5)]
	public void Render_EnglishCounts(string text, string expected, double count) =>
		GrammarKit.Render(text, values => values.Set("count", count)).ShouldBe(expected);

	[Fact]
	public void Render_EnglishNounUsesItsOwnPlural() =>
		GrammarKit
			.Render(
				"{noun.plural(count)}|{count.count(noun)}|{count.count_in_words(noun)}|{target.possessive_of(noun, count)}",
				values => values.Noun("noun", new Noun("mouse", Plural: "mice"))
			)
			.ShouldBe("mice|3 mice|three mice|her mice");

	[Theory]
	[InlineData("{noun}", "loup")]
	[InlineData("{noun.with_article}", "un loup")]
	[InlineData("{noun.with_definite_article}", "le loup")]
	[InlineData("{noun.plural(count)}", "loups")]
	[InlineData("{count.count(noun)}", "3 loups")]
	[InlineData("{target.possessive_of(noun)}", "son loup")]
	[InlineData("{target.possessive_of(noun, count)}", "ses loups")]
	public void Render_French(string text, string expected) =>
		GrammarKit.Render(text, null, Languages.French).ShouldBe(expected);

	[Theory]
	[InlineData("maison", Gender.Feminine, "une maison", "la maison", "sa maison")]
	[InlineData("amie", Gender.Feminine, "une amie", "l'amie", "son amie")]
	[InlineData("héros", Gender.Masculine, "un héros", "le héros", "son héros")]
	public void Render_FrenchGenderAndElision(
		string text,
		Gender gender,
		string indefinite,
		string definite,
		string possessive
	)
	{
		string line =
			"{noun.with_article}|{noun.with_definite_article}|{target.possessive_of(noun)}";

		GrammarKit
			.Render(
				line,
				values => values.Noun("noun", new Noun(text, gender, NoElision: text == "héros")),
				Languages.French
			)
			.ShouldBe($"{indefinite}|{definite}|{possessive}");
	}

	[Theory]
	[InlineData("{noun}", "Wolf")]
	[InlineData("{noun.with_article}", "ein Wolf")]
	[InlineData("{noun.with_definite_article}", "der Wolf")]
	[InlineData("{noun.plural(count)}", "Wölfe")]
	[InlineData("{noun.plural(1)}", "Wolf")]
	[InlineData("{count.count(noun)}", "3 Wölfe")]
	[InlineData("{other.possessive_of(noun)}", "sein Wolf")]
	[InlineData("{target.possessive_of(noun)}", "ihr Wolf")]
	[InlineData("{other.possessive_of(noun, count)}", "seine Wölfe")]
	public void Render_German(string text, string expected) =>
		GrammarKit.Render(text, null, Languages.German).ShouldBe(expected);

	[Theory]
	[InlineData("loup", Gender.Masculine, 3, "trois loups")]
	[InlineData("loup", Gender.Masculine, 1, "un loup")]
	[InlineData("maison", Gender.Feminine, 1, "une maison")]
	[InlineData("loup", Gender.Masculine, 0, "zéro loup")]
	[InlineData("maison", Gender.Feminine, 21, "vingt-et-une maisons")]
	[InlineData("loup", Gender.Masculine, 21, "vingt-et-un loups")]
	[InlineData("maison", Gender.Feminine, 11, "onze maisons")]
	public void Render_FrenchCountInWords(
		string text,
		Gender gender,
		double count,
		string expected
	) =>
		GrammarKit
			.Render(
				"{count.count_in_words(noun)}",
				values => values.Noun("noun", new Noun(text, gender)).Set("count", count),
				Languages.French
			)
			.ShouldBe(expected);

	[Theory]
	[InlineData("Wolf", Gender.Masculine, "Wölfe", 3, "drei Wölfe")]
	[InlineData("Wolf", Gender.Masculine, "Wölfe", 1, "ein Wolf")]
	[InlineData("Katze", Gender.Feminine, "Katzen", 1, "eine Katze")]
	[InlineData("Haus", Gender.Neuter, "Häuser", 1, "ein Haus")]
	[InlineData("Wolf", Gender.Masculine, "Wölfe", 0, "null Wölfe")]
	[InlineData("Katze", Gender.Feminine, "Katzen", 21, "einundzwanzig Katzen")]
	public void Render_GermanCountInWords(
		string text,
		Gender gender,
		string plural,
		double count,
		string expected
	) =>
		GrammarKit
			.Render(
				"{count.count_in_words(noun)}",
				values => values.Noun("noun", new Noun(text, gender, plural)).Set("count", count),
				Languages.German
			)
			.ShouldBe(expected);

	[Fact]
	public void Render_FrenchCountInWordsWithoutGenderRendersNothingForOne() =>
		GrammarKit
			.Render(
				"{count.count_in_words(noun)}",
				values => values.Noun("noun", new Noun("loup")).Set("count", 1),
				Languages.French
			)
			.ShouldBeEmpty();

	[Fact]
	public void Render_GermanFeminineGetsAnEnding() =>
		GrammarKit
			.Render(
				"{noun.with_article}|{noun.with_definite_article}|{other.possessive_of(noun)}",
				values => values.Noun("noun", new Noun("Katze", Gender.Feminine, "Katzen")),
				Languages.German
			)
			.ShouldBe("eine Katze|die Katze|seine Katze");

	[Theory]
	[InlineData("{count.count(noun)}", "3匹")]
	[InlineData("{count.count_in_words(noun)}", "三匹")]
	public void Render_Japanese(string text, string expected) =>
		GrammarKit.Render(text, null, Languages.Japanese).ShouldBe(expected);

	[Theory]
	[InlineData("{count.count(noun)}", 3, "3只猫")]
	[InlineData("{count.count_in_words(noun)}", 2, "两只猫")]
	public void Render_Chinese(string text, double count, string expected) =>
		GrammarKit
			.Render(text, values => values.Set("count", count), Languages.Chinese)
			.ShouldBe(expected);

	[Theory]
	[InlineData("{noun.plural(count)}")]
	[InlineData("{count.count(noun)}")]
	[InlineData("{target.possessive_of(noun, count)}")]
	public void Render_GermanNounWithoutAPluralRendersNothing(string text) =>
		GrammarKit
			.Render(
				text,
				values => values.Noun("noun", new Noun("Wolf", Gender.Masculine)),
				Languages.German
			)
			.ShouldBeEmpty();

	[Theory]
	[InlineData("{noun.with_article}", "fr")]
	[InlineData("{noun.with_definite_article}", "fr")]
	[InlineData("{target.possessive_of(noun)}", "fr")]
	[InlineData("{noun.with_article}", "de")]
	[InlineData("{target.possessive_of(noun)}", "de")]
	public void Render_ANounWithoutAGenderRendersNothing(string text, string code) =>
		GrammarKit
			.Render(text, values => values.Noun("noun", new Noun("x")), Languages.Get(code))
			.ShouldBeEmpty();

	[Fact]
	public void Render_FrenchNeuterNounRendersNothing() =>
		GrammarKit
			.Render(
				"{noun.with_article}",
				values => values.Noun("noun", new Noun("x", Gender.Neuter)),
				Languages.French
			)
			.ShouldBeEmpty();

	[Theory]
	[InlineData("{noun.with_article}")]
	[InlineData("{noun.plural(count)}")]
	[InlineData("{target.possessive_of(noun)}")]
	public void Render_AnUnsetNounIsEmpty(string text) =>
		GrammarKit.Render(text, values => values.Clear().Set("count", 3)).ShouldBeEmpty();

	[Fact]
	public void Render_ACountWithoutANounStaysTheNumber() =>
		GrammarKit
			.Render("{count.count(noun)}", values => values.Clear().Set("count", 3))
			.ShouldBe("3");

	[Fact]
	public void Render_UnsetPersonHasNoPossessive() =>
		GrammarKit
			.Render("{target.possessive_of(noun)}", values =>
				values.Person("other", "Jory", Languages.English.Pronouns.He)
			)
			.ShouldBe("her wolf");

	[Theory]
	[InlineData("{noun.with_article}", "ru", "only available in English, French or German")]
	[InlineData("{noun.plural(count)}", "ja", "only available in English, French or German")]
	[InlineData(
		"{target.possessive_of(noun)}",
		"ko",
		"only available in English, French or German"
	)]
	[InlineData(
		"{count.count(noun)}",
		"ru",
		"only available in English, French, German, Japanese or Chinese"
	)]
	public void Parse_NounMembersAreCheckedPerLanguage(string text, string code, string phrase)
	{
		TemplateError error = GrammarKit.Errors(text, Languages.Get(code))[0];

		error.Code.ShouldBe("T041");
		error.Message.ShouldContain($"is {phrase}, but this template's language is");
	}

	[Theory]
	[InlineData("{noun.owner}", "T040")]
	[InlineData("{noun.in_words}", "T040")]
	[InlineData("{noun.subject}", "T040")]
	[InlineData("{noun.title_case}", "T040")]
	[InlineData("{target.with_definite_article}", "T040")]
	[InlineData("{item.possessive_of(noun)}", "T040")]
	[InlineData("{if noun}a{end}", "T020")]
	public void Parse_NounKindMistakes(string text, string code) =>
		GrammarKit.Errors(text)[0].Code.ShouldBe(code);

	[Theory]
	[InlineData(
		"{count.count(item)}",
		"fr",
		"the noun must be a noun slot in French, but item is text"
	)]
	[InlineData(
		"{count.count(\"loup\")}",
		"fr",
		"the noun must be a noun slot in French, not \"loup\""
	)]
	[InlineData("{count.count(\"loup\")}", "ja", "the noun must be a noun slot in Japanese")]
	[InlineData("{count.count(count)}", "en", "but count is a number")]
	[InlineData("{target.possessive_of(target)}", "en", "but target is a person")]
	[InlineData(
		"{target.possessive_of(noun, item)}",
		"en",
		"the count must be a number slot or a whole number"
	)]
	[InlineData("{target.possessive_of(\"\")}", "en", "the noun must be a noun slot")]
	public void Parse_NounArgumentMistakesAreT009(string text, string code, string message)
	{
		TemplateError error = GrammarKit.Errors(text, Languages.Get(code))[0];

		error.Code.ShouldBe("T009");
		error.Message.ShouldContain(message);
	}

	[Theory]
	[InlineData("{count.count(\"wolf\")}")]
	[InlineData("{count.count(item)}")]
	[InlineData("{count.count_in_words(item)}")]
	public void Parse_EnglishKeepsLiteralAndTextNouns(string text) =>
		GrammarKit.Errors(text).ShouldBeEmpty();

	[Fact]
	public void Values_NounOnANonNounSlotThrows() =>
		Should
			.Throw<ArgumentException>(() =>
				GrammarKit.Values(GrammarKit.Schema()).Noun("item", new Noun("x"))
			)
			.Message.ShouldContain("item is text, not a noun");

	[Fact]
	public void Values_TextOnANounSlotPointsToNoun() =>
		Should
			.Throw<ArgumentException>(() =>
				GrammarKit.Values(GrammarKit.Schema()).Set("noun", "wolf")
			)
			.Message.ShouldContain("set it with Noun(name, noun)");

	[Fact]
	public void FromJson_ReadsANounSlot()
	{
		TemplateSchema schema = TemplateSchema.FromJson(
			"""{ "language": "fr", "slots": [ { "name": "animal", "type": "noun" } ] }"""
		);
		TemplateValues values = new TemplateValues(schema).Noun(
			"animal",
			new Noun("loup", Gender.Masculine)
		);

		Template.Parse("{animal.with_article}", schema).Render(values).ShouldBe("Un loup");
	}

	[Fact]
	public void Check_ReportsANounThatLacksWhatTheLanguageNeeds()
	{
		TemplateSchema schema = new TemplateSchema(Languages.German)
			.Noun("animal")
			.Number("n", 0, 3);
		TemplateLibrary library = new(schema);
		library.Add("t", "Da: {animal.with_article}, {n.count(animal)}.");

		TemplateCheck
			.Run(library, new TemplateCheckOptions { SampleText = "Wolf" })
			.Where(issue => issue.Code == "C009")
			.Select(issue => issue.Message)
			.ShouldBe([
				"{animal.with_article} renders nothing for a noun without the Gender or Plural its language needs",
				"{n.count} renders nothing for a noun without the Gender or Plural its language needs",
			]);
	}

	[Fact]
	public void Check_ANounWithItsDataHasNoGap()
	{
		TemplateSchema schema = new TemplateSchema(Languages.English)
			.Noun("animal")
			.Number("n", 0, 3);
		TemplateLibrary library = new(schema);
		library.Add("t", "A {animal} and {n.count(animal)}.");

		TemplateCheck.Run(library).Where(issue => issue.Code == "C009").ShouldBeEmpty();
	}
}
