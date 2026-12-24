using System.Text.Json;
using Auxil.Language;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests person slots and the schema language: values, JSON and the render check.</summary>
public sealed class TemplatePersonTests
{
	private const string SCHEMA_JSON = """
		{ "slots": [ { "name": "hero", "type": "person" }, { "name": "wolves", "type": "number", "min": 0 } ], "language": "en" }
		""";

	[Fact]
	public void Schema_KeepsTheLanguageItWasGiven() =>
		new TemplateSchema(Languages.German).Language.ShouldBeSameAs(Languages.German);

	[Fact]
	public void Person()
	{
		TemplateSchema schema = GrammarKit.Schema();
		Template template = Template.Parse(
			"{target}|{target.subject}|{target.verb(\"go\")}",
			schema
		);
		TemplateValues values = GrammarKit.Values(schema);
		string set = template.Render(values);

		template.Render(values.Clear()).ShouldBe("||");
		set.ShouldBe("Maren|she|goes");

		TemplateSchema schema2 = GrammarKit.Schema();
		TemplateValues values2 = GrammarKit
			.Values(schema2)
			.Person("target", "Sam", Languages.English.Pronouns.They);

		Template.Parse("{target} {target.is}", schema2).Render(values2).ShouldBe("Sam are");

		ArgumentException exception = Should.Throw<ArgumentException>(() =>
			GrammarKit
				.Values(GrammarKit.Schema())
				.Person("item", "Maren", Languages.English.Pronouns.She)
		);

		exception.ParamName.ShouldBe("name");
		exception.Message.ShouldBe(
			"item is text, not a person; Person sets person slots only. (Parameter 'name')"
		);

		Should
			.Throw<ArgumentException>(() =>
				GrammarKit
					.Values(GrammarKit.Schema())
					.Person("targt", "Maren", Languages.English.Pronouns.She)
			)
			.Message.ShouldContain("Did you mean target?");
	}

	[Fact]
	public void Set()
	{
		ArgumentException exception = Should.Throw<ArgumentException>(() =>
			GrammarKit.Values(GrammarKit.Schema()).Set("target", "Maren")
		);

		exception.ParamName.ShouldBe("name");
		exception.Message.ShouldContain("target is a person");
		exception.Message.ShouldContain("set it with Person(name, personName, pronouns)");

		Should
			.Throw<ArgumentException>(() => GrammarKit.Values(GrammarKit.Schema()).Set("target", 1))
			.Message.ShouldContain("set it with Person(name, personName, pronouns)");
	}

	[Fact]
	public void SetProperty_OnAPersonSlotHasNoProperties() =>
		Should
			.Throw<ArgumentException>(() =>
				GrammarKit.Values(GrammarKit.Schema()).SetProperty("target", "obj", "her")
			)
			.Message.ShouldContain("target has no property obj. Its properties: none.");

	[Fact]
	public void FromJson()
	{
		TemplateSchema schema = TemplateSchema.FromJson(SCHEMA_JSON);
		TemplateValues values = new TemplateValues(schema)
			.Person("hero", "Maren", Languages.English.Pronouns.She)
			.Set("wolves", 3);

		Template
			.Parse("{hero.owner} {wolves.count(\"wolf\")} howl.", schema)
			.Render(values)
			.ShouldBe("Maren's 3 wolves howl.");

		Cases.Each(
			(string code, string name) =>
			{
				string json =
					$$"""{ "language": "{{code}}", "slots": [ { "name": "n", "type": "number" } ] }""";

				TemplateSchema.FromJson(json).Language.Name.ShouldBe(name);
			},
			[("fr", "French"), ("de-AT", "German"), ("RU", "Russian")]
		);

		string json2 = """{ "slots": [ { "name": "n", "type": "number" } ], "language": "de" }""";
		TemplateSchema schema2 = TemplateSchema.FromJson(json2);

		Template
			.Parse("{n.in_words}", schema2)
			.Render(new TemplateValues(schema2).Set("n", 21))
			.ShouldBe("Einundzwanzig");

		TemplateSchema schema3 = TemplateSchema.FromJson(
			"""{ "language": "fr", "slots": [ { "name": "item", "type": "text" } ] }"""
		);

		Template.TryParse(
			"{item.with_article}",
			schema3,
			out _,
			out IReadOnlyList<TemplateError> errors
		);

		errors[0].Code.ShouldBe("T041");

		Cases.Each(
			(string json, string message) =>
				Should
					.Throw<JsonException>(() => TemplateSchema.FromJson(json))
					.Message.ShouldContain(message),
			[
				(
					"""{ "language": "xx", "slots": [] }""",
					"\"language\" must be one of: en, fr, de, ru, el, ja, ko, zh."
				),
				("""{ "language": 5, "slots": [] }""", "\"language\" must be one of"),
				(
					"""{ "slots": [ { "name": "a", "type": "person", "properties": ["x"] } ] }""",
					"a: a person slot cannot have \"properties\"."
				),
				(
					"""{ "slots": [ { "name": "a", "type": "people" } ] }""",
					"a: unknown type \"people\"; use text, flag, number, person, noun or oneOf."
				),
				(
					"""{ "lang": "en", "slots": [] }""",
					"Unexpected \"lang\" in the schema; only a \"slots\" array and a \"language\" are allowed."
				),
			]
		);
	}

	[Fact]
	public void Check()
	{
		TemplateSchema schema = new TemplateSchema().Person("hero");
		TemplateLibrary library = new(schema);
		library.Add("t", "{hero.subject} {hero.subject} waves.");

		TemplateCheck
			.Run(library, new TemplateCheckOptions { SampleText = "Sam" })
			.Select(issue => $"{issue.Code} {issue.Input}")
			.ShouldBe([
				"C006 hero=\"Sam\" (she)",
				"C006 hero=\"Sam\" (he)",
				"C006 hero=\"Sam\" (they)",
			]);

		TemplateSchema schema2 = new TemplateSchema().Person("hero");
		TemplateLibrary library2 = new(schema2);
		library2.Add("t", "Hello {hero}!");

		TemplateCheck
			.Run(library2, new TemplateCheckOptions { ReportEmptySlots = true })
			.Select(issue => issue.Code)
			.ShouldContain("C008");
	}
}
