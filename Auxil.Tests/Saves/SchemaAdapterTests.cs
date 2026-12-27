using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Auxil.Saves;

namespace Auxil.Tests.Saves;

/// <summary>Tests for reading old versions: which steps run, what the result looks like, and what is refused.</summary>
public sealed class SchemaAdapterTests
{
	[Fact]
	public void Upgrade_RunsOnlyTheStepsThatAreNeeded() =>
		Cases.Each(
			(string text, int from, string expected) =>
			{
				JsonObject original = Parse(text);
				SchemaUpgrade result = Books().Upgrade(original);

				result.From.ShouldBe(from);
				result.Json.ToJsonString().ShouldBe(expected);
				original.ToJsonString().ShouldBe(text);
			},
			[
				(
					"""{"Name":"Dune"}""",
					1,
					"""{"schema":"books","version":3,"Title":"Dune","Tags":[]}"""
				),
				(
					"""{"Name":"Dune","version":1,"schema":"books"}""",
					1,
					"""{"schema":"books","version":3,"Title":"Dune","Tags":[]}"""
				),
				(
					"""{"schema":"books","version":2,"Title":"Dune"}""",
					2,
					"""{"schema":"books","version":3,"Title":"Dune","Tags":[]}"""
				),
				(
					"""{"version":3,"Title":"Dune","Tags":["a"]}""",
					3,
					"""{"schema":"books","version":3,"Title":"Dune","Tags":["a"]}"""
				),
			]
		);

	[Fact]
	public void Json_GoesThereAndBack()
	{
		JsonSerializerOptions strict = new()
		{
			UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
			AllowTrailingCommas = true,
		};
		string text = Books().ToJson(new BookSave("Dune", ["a"]), strict);

		text.ShouldBe("""{"schema":"books","version":3,"Title":"Dune","Tags":["a"]}""");
		Books().FromJson<BookSave>(text, strict).Title.ShouldBe("Dune");
		Books().FromJson<BookSave>("""{"Name":"Dune",}""", strict).Tags.ShouldBeEmpty();
		Should.Throw<JsonException>(() => Books().FromJson<BookSave>("""{"Name":"Du"""));
		Should.Throw<JsonException>(() => Books().FromJson<BookSave>("""{"Name":1,"Name":2}"""));
		Should.Throw<ArgumentException>(() => Books().ToJson(new[] { 1 }));
		Should.Throw<ArgumentException>(() => Books().ToJson(new { version = 7 }));
	}

	[Fact]
	public void Refused() =>
		Cases.Each(
			(string text, string problem) =>
				Should
					.Throw<SchemaException>(() => Trimmed().FromJson<BookSave>(text))
					.Message.ShouldStartWith(problem),
			[
				("""{"schema":"films","version":2}""", "V001 This is a 'films', but a 'books' is"),
				("""{"schema":"books","version":4}""", "V002 This 'books' is version 4"),
				("{}", "V003 This 'books' is version 1"),
				("""{"version":"2"}""", "V004 The version of a 'books'"),
				("""{"version":0}""", "V004"),
				("""{"version":1.5}""", "V004"),
				("""{"version":null}""", "V004"),
				("""{"version":[1]}""", "V004"),
				("""{"schema":7,"version":2}""", "V004 The schema of a 'books'"),
				("""{"schema":null,"version":2}""", "V004 The schema"),
				("[1]", "V005"),
				("null", "V005"),
			]
		);

	[Fact]
	public void TryUpgrade()
	{
		Books()
			.TryUpgrade(
				Parse("""{"version":9}"""),
				out SchemaUpgrade? result,
				out SchemaProblem? problem
			)
			.ShouldBeFalse();
		(result, problem?.Code).ShouldBe((null, "V002"));

		Books().TryUpgrade(Parse("{}"), out result, out problem).ShouldBeTrue();
		(result?.From, problem).ShouldBe((1, null));

		Trimmed()
			.Upgrade(Parse("""{"version":2,"Title":"Dune"}"""))
			.Json.ToJsonString()
			.ShouldBe("""{"schema":"books","version":3,"Title":"Dune","Tags":[]}""");
	}

	[Fact]
	public void WrongSteps_Throw()
	{
		Cases.Each(
			(Action call, string message) =>
				Should.Throw<ArgumentException>(call).Message.ShouldStartWith(message),
			[
				(
					() => New(3).Step(2, 3, json => json),
					"The next step of 'books' goes from version 1 to 2"
				),
				(
					() => New(3).Step(1, 3, json => json),
					"The next step of 'books' goes from version 1 to 2"
				),
				(
					() => New(3).Step(1, 2, json => json).Step(1, 2, json => json),
					"The next step of 'books' goes from version 2 to 3"
				),
				(
					() => New(1).Step(1, 2, json => json),
					"'books' already has every step up to version 1"
				),
				(() => New(0), string.Empty),
				(() => _ = new SchemaAdapter("books", 2, oldest: 3), string.Empty),
				(() => _ = new SchemaAdapter("books", 2, oldest: 0), string.Empty),
				(() => _ = new SchemaAdapter(" ", 1), string.Empty),
			]
		);

		Should
			.Throw<InvalidOperationException>(() =>
				New(3).Step(1, 2, json => json).Upgrade(Parse("""{"version":3}"""))
			)
			.Message.ShouldBe(
				"'books' is at version 3, but its steps stop at version 2. Add the step from 2 to 3."
			);
	}

	/// <summary>Version 1 had a name, 2 calls it the title, and 3 has tags too.</summary>
	private static SchemaAdapter Books() =>
		New(3)
			.Step(1, 2, json => new JsonObject { ["Title"] = json["Name"]?.DeepClone() })
			.Step(2, 3, AddTags);

	private static SchemaAdapter Trimmed() =>
		new SchemaAdapter("books", 3, oldest: 2).Step(2, 3, AddTags);

	private static SchemaAdapter New(int current) => new("books", current);

	private static JsonObject AddTags(JsonObject json)
	{
		json["Tags"] = new JsonArray();

		return json;
	}

	private static JsonObject Parse(string text) =>
		JsonNode.Parse(text).ShouldBeOfType<JsonObject>();
}
