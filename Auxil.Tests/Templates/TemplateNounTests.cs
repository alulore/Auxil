using Auxil.Language;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests noun slots: articles, plurals, counts and possessives in every language that has them.</summary>
public sealed class TemplateNounTests
{
	[Fact]
	public void Render()
	{
		Cases.Each(
			(string text, string expected) => GrammarKit.Render(text).ShouldBe(expected),
			[
				("{noun}", "wolf"),
				("{noun.with_article}", "a wolf"),
				("{noun.with_definite_article}", "the wolf"),
				("{noun.plural}", "wolves"),
				("{noun.plural(count)}", "wolves"),
				("{noun.plural(1)}", "wolf"),
				("{count.count(noun)}", "3 wolves"),
				("{count.count_in_words(noun)}", "three wolves"),
				("{target.possessive_of(noun)}", "her wolf"),
				("{target.possessive_of(noun, count)}", "her wolves"),
				("{target.possessive_of(noun, 1)}", "her wolf"),
				("{other.possessive_of(noun)}", "his wolf"),
				("{count.count(\"wolf\")}", "3 wolves"),
				("{noun.with_article.cap}", "A wolf"),
			]
		);

		Cases.Each(
			(string text, string expected, double count) =>
				GrammarKit.Render(text, values => values.Set("count", count)).ShouldBe(expected),
			[
				("{noun.plural(count)}", "wolves", 3),
				("{noun.plural(count)}", "wolf", 1),
				("{count.count(noun)}", "1 wolf", 1),
				("{count.count(noun)}", "0 wolves", 0),
				("{count.count_in_words(noun)}", "no wolves", 0),
				("{count.count_in_words(noun)}", "twenty-one wolves", 21),
				("{count.count(noun)}", "1,000 wolves", 1000),
				("{count.count(noun)}", "2.5 wolves", 2.5),
			]
		);

		GrammarKit
			.Render(
				"{noun.plural(count)}|{count.count(noun)}|{count.count_in_words(noun)}|{target.possessive_of(noun, count)}",
				values => values.Noun("noun", new Noun("mouse", Plural: "mice"))
			)
			.ShouldBe("mice|3 mice|three mice|her mice");

		Cases.Each(
			(string text, string expected) =>
				GrammarKit.Render(text, null, Languages.French).ShouldBe(expected),
			[
				("{noun}", "loup"),
				("{noun.with_article}", "un loup"),
				("{noun.with_definite_article}", "le loup"),
				("{noun.plural(count)}", "loups"),
				("{count.count(noun)}", "3 loups"),
				("{target.possessive_of(noun)}", "son loup"),
				("{target.possessive_of(noun, count)}", "ses loups"),
			]
		);

		Cases.Each(
			(string text, Gender gender, string indefinite, string definite, string possessive) =>
			{
				string line =
					"{noun.with_article}|{noun.with_definite_article}|{target.possessive_of(noun)}";

				GrammarKit
					.Render(
						line,
						values =>
							values.Noun("noun", new Noun(text, gender, NoElision: text == "héros")),
						Languages.French
					)
					.ShouldBe($"{indefinite}|{definite}|{possessive}");
			},
			[
				("maison", Gender.Feminine, "une maison", "la maison", "sa maison"),
				("amie", Gender.Feminine, "une amie", "l'amie", "son amie"),
				("héros", Gender.Masculine, "un héros", "le héros", "son héros"),
			]
		);

		Cases.Each(
			(string text, string expected) =>
				GrammarKit.Render(text, null, Languages.German).ShouldBe(expected),
			[
				("{noun}", "Wolf"),
				("{noun.with_article}", "ein Wolf"),
				("{noun.with_definite_article}", "der Wolf"),
				("{noun.plural(count)}", "Wölfe"),
				("{noun.plural(1)}", "Wolf"),
				("{count.count(noun)}", "3 Wölfe"),
				("{other.possessive_of(noun)}", "sein Wolf"),
				("{target.possessive_of(noun)}", "ihr Wolf"),
				("{other.possessive_of(noun, count)}", "seine Wölfe"),
			]
		);

		Cases.Each(
			(string text, Gender gender, double count, string expected) =>
				GrammarKit
					.Render(
						"{count.count_in_words(noun)}",
						values => values.Noun("noun", new Noun(text, gender)).Set("count", count),
						Languages.French
					)
					.ShouldBe(expected),
			[
				("loup", Gender.Masculine, 3, "trois loups"),
				("loup", Gender.Masculine, 1, "un loup"),
				("maison", Gender.Feminine, 1, "une maison"),
				("loup", Gender.Masculine, 0, "zéro loup"),
				("maison", Gender.Feminine, 21, "vingt-et-une maisons"),
				("loup", Gender.Masculine, 21, "vingt-et-un loups"),
				("maison", Gender.Feminine, 11, "onze maisons"),
			]
		);

		Cases.Each(
			(string text, Gender gender, string plural, double count, string expected) =>
				GrammarKit
					.Render(
						"{count.count_in_words(noun)}",
						values =>
							values.Noun("noun", new Noun(text, gender, plural)).Set("count", count),
						Languages.German
					)
					.ShouldBe(expected),
			[
				("Wolf", Gender.Masculine, "Wölfe", 3, "drei Wölfe"),
				("Wolf", Gender.Masculine, "Wölfe", 1, "ein Wolf"),
				("Katze", Gender.Feminine, "Katzen", 1, "eine Katze"),
				("Haus", Gender.Neuter, "Häuser", 1, "ein Haus"),
				("Wolf", Gender.Masculine, "Wölfe", 0, "null Wölfe"),
				("Katze", Gender.Feminine, "Katzen", 21, "einundzwanzig Katzen"),
			]
		);

		GrammarKit
			.Render(
				"{count.count_in_words(noun)}",
				values => values.Noun("noun", new Noun("loup")).Set("count", 1),
				Languages.French
			)
			.ShouldBeEmpty();
		GrammarKit
			.Render(
				"{noun.with_article}|{noun.with_definite_article}|{other.possessive_of(noun)}",
				values => values.Noun("noun", new Noun("Katze", Gender.Feminine, "Katzen")),
				Languages.German
			)
			.ShouldBe("eine Katze|die Katze|seine Katze");

		Cases.Each(
			(string text, string expected) =>
				GrammarKit.Render(text, null, Languages.Japanese).ShouldBe(expected),
			[("{count.count(noun)}", "3匹"), ("{count.count_in_words(noun)}", "三匹")]
		);

		Cases.Each(
			(string text, double count, string expected) =>
				GrammarKit
					.Render(text, values => values.Set("count", count), Languages.Chinese)
					.ShouldBe(expected),
			[("{count.count(noun)}", 3, "3只猫"), ("{count.count_in_words(noun)}", 2, "两只猫")]
		);

		Cases.Each(
			(string text) =>
				GrammarKit
					.Render(
						text,
						values => values.Noun("noun", new Noun("Wolf", Gender.Masculine)),
						Languages.German
					)
					.ShouldBeEmpty(),
			["{noun.plural(count)}", "{count.count(noun)}", "{target.possessive_of(noun, count)}"]
		);

		Cases.Each(
			(string text, string code) =>
				GrammarKit
					.Render(text, values => values.Noun("noun", new Noun("x")), Languages.Get(code))
					.ShouldBeEmpty(),
			[
				("{noun.with_article}", "fr"),
				("{noun.with_definite_article}", "fr"),
				("{target.possessive_of(noun)}", "fr"),
				("{noun.with_article}", "de"),
				("{target.possessive_of(noun)}", "de"),
			]
		);

		GrammarKit
			.Render(
				"{noun.with_article}",
				values => values.Noun("noun", new Noun("x", Gender.Neuter)),
				Languages.French
			)
			.ShouldBeEmpty();

		Cases.Each(
			(string text) =>
				GrammarKit.Render(text, values => values.Clear().Set("count", 3)).ShouldBeEmpty(),
			["{noun.with_article}", "{noun.plural(count)}", "{target.possessive_of(noun)}"]
		);

		GrammarKit
			.Render("{count.count(noun)}", values => values.Clear().Set("count", 3))
			.ShouldBe("3");
		GrammarKit
			.Render("{target.possessive_of(noun)}", values =>
				values.Person("other", "Jory", Languages.English.Pronouns.He)
			)
			.ShouldBe("her wolf");
	}

	[Fact]
	public void Parse()
	{
		Cases.Each(
			(string text, string code, string phrase) =>
			{
				TemplateError error = GrammarKit.Errors(text, Languages.Get(code))[0];

				error.Code.ShouldBe("T041");
				error.Message.ShouldContain($"is {phrase}, but this template's language is");
			},
			[
				("{noun.with_article}", "ru", "only available in English, French or German"),
				("{noun.plural(count)}", "ja", "only available in English, French or German"),
				(
					"{target.possessive_of(noun)}",
					"ko",
					"only available in English, French or German"
				),
				(
					"{count.count(noun)}",
					"ru",
					"only available in English, French, German, Japanese or Chinese"
				),
			]
		);

		Cases.Each(
			(string text, string code) => GrammarKit.Errors(text)[0].Code.ShouldBe(code),
			[
				("{noun.owner}", "T040"),
				("{noun.in_words}", "T040"),
				("{noun.subject}", "T040"),
				("{noun.title_case}", "T040"),
				("{target.with_definite_article}", "T040"),
				("{item.possessive_of(noun)}", "T040"),
				("{if noun}a{end}", "T020"),
			]
		);

		Cases.Each(
			(string text, string code, string message) =>
			{
				TemplateError error = GrammarKit.Errors(text, Languages.Get(code))[0];

				error.Code.ShouldBe("T009");
				error.Message.ShouldContain(message);
			},
			[
				(
					"{count.count(item)}",
					"fr",
					"the noun must be a noun slot in French, but item is text"
				),
				(
					"{count.count(\"loup\")}",
					"fr",
					"the noun must be a noun slot in French, not \"loup\""
				),
				("{count.count(\"loup\")}", "ja", "the noun must be a noun slot in Japanese"),
				("{count.count(count)}", "en", "but count is a number"),
				("{target.possessive_of(target)}", "en", "but target is a person"),
				(
					"{target.possessive_of(noun, item)}",
					"en",
					"the count must be a number slot or a whole number"
				),
				("{target.possessive_of(\"\")}", "en", "the noun must be a noun slot"),
			]
		);

		Cases.Each(
			(string text) => GrammarKit.Errors(text).ShouldBeEmpty(),
			["{count.count(\"wolf\")}", "{count.count(item)}", "{count.count_in_words(item)}"]
		);
	}

	[Fact]
	public void Values()
	{
		Should
			.Throw<ArgumentException>(() =>
				GrammarKit.Values(GrammarKit.Schema()).Noun("item", new Noun("x"))
			)
			.Message.ShouldContain("item is text, not a noun");
		Should
			.Throw<ArgumentException>(() =>
				GrammarKit.Values(GrammarKit.Schema()).Set("noun", "wolf")
			)
			.Message.ShouldContain("set it with Noun(name, noun)");
	}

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
	public void Check()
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

		TemplateSchema schema2 = new TemplateSchema(Languages.English)
			.Noun("animal")
			.Number("n", 0, 3);
		TemplateLibrary library2 = new(schema2);
		library2.Add("t", "A {animal} and {n.count(animal)}.");

		TemplateCheck.Run(library2).Where(issue => issue.Code == "C009").ShouldBeEmpty();
	}
}
