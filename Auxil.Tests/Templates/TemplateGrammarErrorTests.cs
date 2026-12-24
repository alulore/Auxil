using Auxil.Language;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests that grammar members used on the wrong slot kind, language or arguments are parse errors.</summary>
public sealed class TemplateGrammarErrorTests
{
	[Fact]
	public void Parse()
	{
		Cases.Each(
			(string text, string code, string message) =>
			{
				TemplateError error = GrammarKit.Errors(text)[0];

				error.Code.ShouldBe(code);
				error.Message.ShouldContain(message);
				error.Message.ShouldContain("Valid here: ");
			},
			[
				(
					"{target.plural}",
					"T040",
					"{target} is a person slot, but \"plural\" only works on text, one-of or noun slots."
				),
				(
					"{item.subject}",
					"T040",
					"{item} is a text slot, but \"subject\" only works on person slots."
				),
				("{item.name}", "T040", "but \"name\" only works on person slots."),
				(
					"{item.in_words}",
					"T040",
					"{item} is a text slot, but \"in_words\" only works on number slots."
				),
				(
					"{n.with_article}",
					"T040",
					"{n} is a number slot, but \"with_article\" only works on text, one-of or noun slots."
				),
				(
					"{tie.in_words}",
					"T040",
					"{tie} is a one-of slot, but \"in_words\" only works on number slots."
				),
				("{n.owner}", "T040", "\"owner\" only works on text, one-of or person slots."),
				(
					"{target.subject.object}",
					"T040",
					"after a property or transform the value is text, but \"object\" only works on person slots."
				),
				(
					"{count.in_words.in_words}",
					"T040",
					"after a property or transform the value is text, but \"in_words\" only works on number slots."
				),
				(
					"{target.subject.verb(\"go\").roughly}",
					"T040",
					"\"roughly\" only works on number slots."
				),
			]
		);

		Cases.Each(
			(string text, string suggestion) =>
			{
				TemplateError error = GrammarKit.Errors(text)[0];

				error.Code.ShouldBe("T006");
				error.Message.ShouldContain(suggestion);
			},
			[
				("{target.subjet}", "Did you mean \"subject\"?"),
				("{target.reflexiv}", "Did you mean \"reflexive\"?"),
				("{item.with_artcle}", "Did you mean \"with_article\"?"),
				("{item.titlecase}", "Did you mean \"title_case\"?"),
				("{n.in_word}", "Did you mean \"in_words\"?"),
				("{n.ordinal_in_word}", "Did you mean \"ordinal_in_words\"?"),
				("{count.count_in_wrds(\"x\")}", "Did you mean \"count_in_words\"?"),
				("{tag.ob}", "Did you mean \"obj\"?"),
			]
		);

		TemplateError error2 = GrammarKit.Errors("{item.subjet}")[0];

		error2.Code.ShouldBe("T006");
		error2.Message.ShouldContain(
			"Did you mean \"subject\"? It does not work here: {item} is a text slot. Valid here: "
		);

		TemplateError error3 = GrammarKit.Errors("{item.with_artcle}", Languages.French)[0];

		error3.Code.ShouldBe("T006");
		error3.Message.ShouldContain(
			"Did you mean \"with_article\"? It is English-only, but this template's language is French (fr). Valid here: "
		);

		TemplateError error4 = GrammarKit.Errors("{target.qqqqqq}")[0];

		error4.Code.ShouldBe("T006");
		error4.Message.ShouldContain("\"qqqqqq\"");
		error4.Message.ShouldNotContain("Did you mean");

		Cases.Each(
			(string text, string code, string language) =>
			{
				TemplateError error = GrammarKit.Errors(text, Languages.Get(code))[0];

				error.Code.ShouldBe("T041");
				error.Message.ShouldContain(
					$"is English-only, but this template's language is {language}."
				);
				error.Message.ShouldContain("Valid here: ");
			},
			[
				("{item.with_article}", "fr", "French (fr)"),
				("{item.plural}", "de", "German (de)"),
				("{target.owner}", "ru", "Russian (ru)"),
				("{target.verb(\"go\")}", "fr", "French (fr)"),
				("{count.roughly}", "ja", "Japanese (ja)"),
				("{count.time_ago}", "el", "Greek (el)"),
			]
		);

		Cases.Each(
			(string code, string text) =>
				GrammarKit.Errors(text, Languages.Get(code)).ShouldBeEmpty(),
			[
				("fr", "{n.in_words} {n.ordinal} {n.ordinal_in_words} {target.subject}"),
				("ru", "{n.in_words} {n.ordinal} {n.ordinal_in_words} {target.reflexive}"),
				("ja", "{n.in_words.cap} {n.ordinal}"),
			]
		);

		Cases.Each(
			(string text, string message) =>
			{
				TemplateError error = GrammarKit.Errors(text)[0];

				error.Code.ShouldBe("T009");
				error.Message.ShouldContain(message);
			},
			[
				(
					"{wolf.plural(item)}",
					"plural: the count must be a number slot or a whole number, but item is text"
				),
				("{wolf.plural(tie)}", "but tie is one of: none, lover"),
				(
					"{wolf.plural(2.5)}",
					"the count must be a number slot or a whole number, not 2.5"
				),
				(
					"{wolf.plural(\"3\")}",
					"the count must be a number slot or a whole number, not \"3\""
				),
				(
					"{count.verb(3)}",
					"verb: the word must be a quoted word such as \"look\" or a text slot, not 3"
				),
				("{count.verb(\"\")}", "verb: the word must be a quoted word"),
				("{count.verb(\" \")}", "verb: the word must be a quoted word"),
				("{count.verb(n)}", "but n is a number"),
				("{count.count(2)}", "count: the noun must be a noun slot"),
			]
		);

		Cases.Each(
			(string text, string message) =>
			{
				TemplateError error = GrammarKit.Errors(text)[0];

				error.Code.ShouldBe("T008");
				error.Message.ShouldBe(message);
			},
			[
				("{target.verb}", "transform verb takes 1 argument but got 0"),
				("{item.verb}", "transform verb takes 1 argument but got 0"),
				("{count.count}", "transform count takes 1 argument but got 0"),
				(
					"{wolf.plural(count, count)}",
					"transform plural takes 0 or 1 arguments but got 2"
				),
				("{item.with_article(1)}", "transform with_article takes 0 arguments but got 1"),
				("{target.verb(\"a\", \"b\")}", "transform verb takes 1 argument but got 2"),
			]
		);

		Cases.Each(
			(string text) =>
				GrammarKit
					.Errors(text)[0]
					.Message.ShouldContain("is a property and takes no arguments"),
			["{target.subject(1)}", "{target.name(\"x\")}"]
		);

		GrammarKit.Errors("{if target}a{end}")[0].Code.ShouldBe("T020");
		GrammarKit
			.Errors("{target.plural} {item.subject} {n.with_article}")
			.Select(error => error.Code)
			.ShouldBe(["T040", "T040", "T040"]);
	}

	[Fact]
	public void Parse_PersonInAConditionIsAnError()
	{
		TemplateError error = GrammarKit.Errors("{if target == \"x\"}a{end}")[0];

		error.Code.ShouldBe("T020");
		error.Message.ShouldContain("target is a person");
		error.Message.ShouldContain("use a flag or a one-of slot");
	}

	[Fact]
	public void Schema()
	{
		Cases.Each(
			(string name) =>
				Should
					.Throw<ArgumentException>(() =>
						new TemplateSchema().Transform(name, (value, _) => value)
					)
					.Message.ShouldContain("is a built-in grammar transform"),
			["plural", "owner", "in_words", "verb"]
		);

		Cases.Each(
			(string name) =>
				Should
					.Throw<ArgumentException>(() => new TemplateSchema().Text("x", name))
					.Message.ShouldContain("is also a transform"),
			["plural", "count", "title_case"]
		);

		TemplateSchema schema = new TemplateSchema(Languages.English)
			.Text("x", "subject", "name")
			.WithTidy(TemplateTidy.None);
		TemplateValues values = new TemplateValues(schema)
			.Set("x", "a")
			.SetProperty("x", "subject", "S")
			.SetProperty("x", "name", "N");

		Template.Parse("{x.subject}{x.name}", schema).Render(values).ShouldBe("SN");
	}
}
