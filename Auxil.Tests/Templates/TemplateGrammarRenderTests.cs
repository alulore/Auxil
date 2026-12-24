using Auxil.Language;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests that the grammar members of person, text and number slots render as the language says.</summary>
public sealed class TemplateGrammarRenderTests
{
	public static TheoryData<PronounSet, string> Pronouns =>
		new()
		{
			{ Languages.English.Pronouns.She, "She looks tired." },
			{ Languages.English.Pronouns.He, "He looks tired." },
			{ Languages.English.Pronouns.They, "They look tired." },
			{ Languages.English.Pronouns.You, "You look tired." },
			{ Languages.English.Pronouns.I, "I look tired." },
		};

	[Fact]
	public void Render()
	{
		Cases.Each(
			(string text, string expected) => GrammarKit.Render(text).ShouldBe(expected),
			[
				("{target}", "Maren"),
				("{target.name}", "Maren"),
				("{target.subject}", "she"),
				("{target.object}", "her"),
				("{target.possessive}", "her"),
				("{target.possessive_alone}", "hers"),
				("{target.reflexive}", "herself"),
				("{target.is}", "is"),
				("{target.was}", "was"),
				("{target.has}", "has"),
				("{other.possessive_alone}", "his"),
				("{target.owner}", "Maren's"),
				("{target.verb(\"look\")}", "looks"),
				("{other.verb(\"try\")}", "tries"),
				("{target.owner} cat and {other.owner} dog", "Maren's cat and Jory's dog"),
				("{target.subject.cap}", "She"),
				("{target.owner.upper}", "MAREN'S"),
				("{target.name.with_article}", "a Maren"),
				("{target.name.plural}", "Marens"),
				("{item.with_article}", "an old lantern"),
				("{wolf.with_article}", "a wolf"),
				("{item.plural}", "old lanterns"),
				("{wolf.plural}", "wolves"),
				("{wolf.plural(count)}", "wolves"),
				("{wolf.plural(1)}", "wolf"),
				("{wolf.plural(0)}", "wolves"),
				("{item.plural(2)}", "old lanterns"),
				("{wolf.owner}", "wolf's"),
				("{item.title_case}", "Old Lantern"),
				("{wolf.verb(\"howl\")}", "howls"),
				("{tag.obj.with_article}", "a tagged"),
				("{item.with_article.cap}", "An old lantern"),
				("{count.in_words}", "three"),
				("{n.in_words}", "twenty-one"),
				("{n.ordinal}", "21st"),
				("{n.ordinal_in_words}", "twenty-first"),
				("{count.roughly}", "a few"),
				("{count.count(\"wolf\")}", "3 wolves"),
				("{count.count_in_words(\"wolf\")}", "three wolves"),
				("{n.count_in_words(item)}", "twenty-one old lanterns"),
				("{count.time_ago}", "three days ago"),
				("{count.time_from_now}", "in three days"),
				("{count.verb(\"look\")}", "look"),
				("{count.in_words.cap}", "Three"),
				("{count.in_words.with_article}", "a three"),
			]
		);

		GrammarKit
			.RenderTidy("{target.subject} gave {item.with_article} to {other.object}.")
			.ShouldBe("She gave an old lantern to him.");
		GrammarKit
			.RenderTidy("{target.owner} lantern and {other.owner} \"{other.owner}\" cat.")
			.ShouldBe("Maren's lantern and Jory's \"Jory's\" cat.");

		Cases.Each(
			(double count, string expected) =>
				GrammarKit
					.RenderTidy("{count} {wolf.plural(count)} howled.", values =>
						values.Set("count", count)
					)
					.ShouldBe(expected),
			[
				(3, "3 wolves howled."),
				(1, "1 wolf howled."),
				(0, "0 wolves howled."),
				(2.5, "2.5 wolves howled."),
			]
		);

		Cases.Each(
			(PronounSet pronouns, string expected) =>
				GrammarKit
					.RenderTidy("{target.subject} {target.verb(\"look\")} tired.", values =>
						values.Person("target", "Maren", pronouns)
					)
					.ShouldBe(expected),
			[.. Pronouns.Select(row => row.Data)]
		);

		Cases.Each(
			(string name, string expected) =>
				GrammarKit
					.Render("{target.owner} lantern", values =>
						values.Person("target", name, Languages.English.Pronouns.She)
					)
					.ShouldBe(expected),
			[("Maren", "Maren's lantern"), ("James", "James's lantern"), ("NASA", "NASA's lantern")]
		);

		Cases.Each(
			(double count, string expected) =>
				GrammarKit
					.Render("{count.count_in_words(\"wolf\")}", values =>
						values.Set("count", count)
					)
					.ShouldBe(expected),
			[
				(0, "no wolves"),
				(1, "one wolf"),
				(21, "twenty-one wolves"),
				(1000, "one thousand wolves"),
			]
		);

		Cases.Each(
			(double count, string expected) =>
				GrammarKit
					.Render("{count.roughly}", values => values.Set("count", count))
					.ShouldBe(expected),
			[(0, "none"), (2, "a couple"), (7, "several"), (1500, "thousands")]
		);

		Cases.Each(
			(double count, string expected) =>
				GrammarKit
					.Render("{count.verb(\"look\")}", values => values.Set("count", count))
					.ShouldBe(expected),
			[(1, "looks"), (2, "look"), (0, "look")]
		);

		Cases.Each(
			(double days, string ago, string fromNow) =>
			{
				string text = "{count.time_ago}|{count.time_from_now}";

				GrammarKit
					.Render(text, values => values.Set("count", days))
					.ShouldBe($"{ago}|{fromNow}");
			},
			[
				(0.5, "12 hours ago", "in 12 hours"),
				(1, "yesterday", "tomorrow"),
				(-2, "in two days", "two days ago"),
				(0, "just now", "in a moment"),
			]
		);

		Cases.Each(
			(string code, string text, string expected) =>
				GrammarKit.Render(text, null, Languages.Get(code)).ShouldBe(expected),
			[
				("fr", "{n.ordinal}", "21e"),
				("de", "{n.in_words}", "einundzwanzig"),
				("de", "{n.ordinal}", "21."),
				("fr", "{n.in_words}", "vingt-et-un"),
				("ru", "{n.ordinal}", "21-й"),
				(
					"fr",
					"{target}, {target.subject}, {target.object}, {target.reflexive}",
					"Maren, elle, elle, se"
				),
				("ru", "{target.subject} {target.possessive} {target.reflexive}", "она её себя"),
				("ja", "{target.subject}{target.possessive}", "彼女彼女の"),
			]
		);

		Cases.Each(
			(string text, double value, string expected) =>
				GrammarKit.Render(text, values => values.Set("n", value)).ShouldBe(expected),
			[
				("{n.in_words}", 2.5, "2.5"),
				("{n.ordinal}", 0.1, "0.1"),
				("{n.roughly}", -3, "-3"),
				("{n.in_words}", -3, "minus three"),
				("{n.count(\"wolf\")}", 1.5, "1.5 wolves"),
				("{n.time_ago}", 1e300, "29,247 years ago"),
			]
		);

		Cases.Each(
			(string text) => GrammarKit.Render(text, values => values.Clear()).ShouldBeEmpty(),
			[
				"{n.in_words}",
				"{n.ordinal}",
				"{n.count(\"wolf\")}",
				"{n.time_ago}",
				"{n.verb(\"look\")}",
			]
		);

		Cases.Each(
			(string text) =>
				GrammarKit.Render(text, values => values.Clear().Set("count", 2)).ShouldBeEmpty(),
			[
				"{target.subject}",
				"{target.owner}",
				"{target.verb(\"look\")}",
				"{item.with_article}",
				"{item.plural(count)}",
				"{item.verb(\"look\")}",
			]
		);

		TemplateSchema schema = GrammarKit.Schema();
		Template template = Template.Parse("Hi[ {target}, {target.subject} waves]!", schema);
		TemplateValues values2 = GrammarKit.Values(schema);
		string shown = template.Render(values2);

		template.Render(values2.Clear()).ShouldBe("Hi!");
		shown.ShouldBe("Hi Maren, she waves!");
	}
}
