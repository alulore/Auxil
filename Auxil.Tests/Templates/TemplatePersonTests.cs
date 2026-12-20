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
	public void Person_SetsNameAndPronounsAndClearForgetsThem()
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
	}

	[Fact]
	public void Person_ReplacesThePronounsOfAnEarlierCall()
	{
		TemplateSchema schema = GrammarKit.Schema();
		TemplateValues values = GrammarKit
			.Values(schema)
			.Person("target", "Sam", Languages.English.Pronouns.They);

		Template.Parse("{target} {target.is}", schema).Render(values).ShouldBe("Sam are");
	}

	[Fact]
	public void Person_OnANonPersonSlotThrowsAndNamesTheKind()
	{
		ArgumentException exception = Should.Throw<ArgumentException>(() =>
			GrammarKit
				.Values(GrammarKit.Schema())
				.Person("item", "Maren", Languages.English.Pronouns.She)
		);

		exception.ParamName.ShouldBe("name");
		exception.Message.ShouldBe(
			"item is text, not a person; Person sets person slots only. (Parameter 'name')"
		);
	}

	[Fact]
	public void Person_OnAnUnknownSlotSuggestsTheClosest() =>
		Should
			.Throw<ArgumentException>(() =>
				GrammarKit
					.Values(GrammarKit.Schema())
					.Person("targt", "Maren", Languages.English.Pronouns.She)
			)
			.Message.ShouldContain("Did you mean target?");

	[Fact]
	public void Set_TextOnAPersonSlotPointsToPerson()
	{
		ArgumentException exception = Should.Throw<ArgumentException>(() =>
			GrammarKit.Values(GrammarKit.Schema()).Set("target", "Maren")
		);

		exception.ParamName.ShouldBe("name");
		exception.Message.ShouldContain("target is a person");
		exception.Message.ShouldContain("set it with Person(name, personName, pronouns)");
	}

	[Fact]
	public void Set_NumberOnAPersonSlotPointsToPerson() =>
		Should
			.Throw<ArgumentException>(() => GrammarKit.Values(GrammarKit.Schema()).Set("target", 1))
			.Message.ShouldContain("set it with Person(name, personName, pronouns)");

	[Fact]
	public void SetProperty_OnAPersonSlotHasNoProperties() =>
		Should
			.Throw<ArgumentException>(() =>
				GrammarKit.Values(GrammarKit.Schema()).SetProperty("target", "obj", "her")
			)
			.Message.ShouldContain("target has no property obj. Its properties: none.");

	[Fact]
	public void FromJson_ReadsAPersonSlotAndTheLanguage()
	{
		TemplateSchema schema = TemplateSchema.FromJson(SCHEMA_JSON);
		TemplateValues values = new TemplateValues(schema)
			.Person("hero", "Maren", Languages.English.Pronouns.She)
			.Set("wolves", 3);

		Template
			.Parse("{hero.owner} {wolves.count(\"wolf\")} howl.", schema)
			.Render(values)
			.ShouldBe("Maren's 3 wolves howl.");
	}

	[Theory]
	[InlineData("fr", "French")]
	[InlineData("de-AT", "German")]
	[InlineData("RU", "Russian")]
	public void FromJson_LanguageIsFoundByCodeInAnyKeyOrder(string code, string name)
	{
		string json =
			$$"""{ "language": "{{code}}", "slots": [ { "name": "n", "type": "number" } ] }""";

		TemplateSchema.FromJson(json).Language.Name.ShouldBe(name);
	}

	[Fact]
	public void FromJson_LanguageAfterTheSlotsStillApplies()
	{
		string json = """{ "slots": [ { "name": "n", "type": "number" } ], "language": "de" }""";
		TemplateSchema schema = TemplateSchema.FromJson(json);

		Template
			.Parse("{n.in_words}", schema)
			.Render(new TemplateValues(schema).Set("n", 21))
			.ShouldBe("Einundzwanzig");
	}

	[Fact]
	public void FromJson_AnEnglishOnlyMemberInAFrenchSchemaIsT041()
	{
		TemplateSchema schema = TemplateSchema.FromJson(
			"""{ "language": "fr", "slots": [ { "name": "item", "type": "text" } ] }"""
		);

		Template.TryParse(
			"{item.with_article}",
			schema,
			out _,
			out IReadOnlyList<TemplateError> errors
		);

		errors[0].Code.ShouldBe("T041");
	}

	[Theory]
	[InlineData(
		"""{ "language": "xx", "slots": [] }""",
		"\"language\" must be one of: en, fr, de, ru, el, ja, ko, zh."
	)]
	[InlineData("""{ "language": 5, "slots": [] }""", "\"language\" must be one of")]
	[InlineData(
		"""{ "slots": [ { "name": "a", "type": "person", "properties": ["x"] } ] }""",
		"a: a person slot cannot have \"properties\"."
	)]
	[InlineData(
		"""{ "slots": [ { "name": "a", "type": "people" } ] }""",
		"a: unknown type \"people\"; use text, flag, number, person, noun or oneOf."
	)]
	[InlineData(
		"""{ "lang": "en", "slots": [] }""",
		"Unexpected \"lang\" in the schema; only a \"slots\" array and a \"language\" are allowed."
	)]
	public void FromJson_RejectsBadLanguageAndPersonSlots(string json, string message) =>
		Should
			.Throw<JsonException>(() => TemplateSchema.FromJson(json))
			.Message.ShouldContain(message);

	[Fact]
	public void Check_SamplesAPersonWithEveryPronounSet()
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
	}

	[Fact]
	public void Check_ReportsAnUnguardedPersonThatMayBeEmpty()
	{
		TemplateSchema schema = new TemplateSchema().Person("hero");
		TemplateLibrary library = new(schema);
		library.Add("t", "Hello {hero}!");

		TemplateCheck
			.Run(library, new TemplateCheckOptions { ReportEmptySlots = true })
			.Select(issue => issue.Code)
			.ShouldContain("C008");
	}
}
