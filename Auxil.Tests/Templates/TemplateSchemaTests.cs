using System.Text.Json;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests for schema building, JSON loading and the values built against it.</summary>
public sealed class TemplateSchemaTests
{
	[Fact]
	public void Text_Works()
	{
		Should.Throw<ArgumentException>(() => new TemplateSchema().Text("a").Flag("a"));

		Cases.Each(
			(string name) => Should.Throw<ArgumentException>(() => new TemplateSchema().Text(name)),
			["", "1a", "a b", "a-b", "é"]
		);

		Should.Throw<ArgumentException>(() => new TemplateSchema().Text("who", "upper"));
		Should.Throw<ArgumentException>(() => new TemplateSchema().Text("who", "obj", "obj"));
	}

	[Fact]
	public void Flag_KeywordNameThrows() =>
		Cases.Each(
			(string name) => Should.Throw<ArgumentException>(() => new TemplateSchema().Flag(name)),
			["if", "else", "end", "and", "or", "not", "true", "false"]
		);

	[Fact]
	public void OneOf()
	{
		Should.Throw<ArgumentException>(() => new TemplateSchema().OneOf("tie"));
		Should.Throw<ArgumentException>(() => new TemplateSchema().OneOf("tie", "a", "a"));
	}

	[Fact]
	public void Number()
	{
		Should.Throw<ArgumentException>(() => new TemplateSchema().Number("n", 2, 1));
		Should.Throw<ArgumentException>(() => new TemplateSchema().Number("n", double.NaN));
	}

	[Fact]
	public void Transform()
	{
		Should.Throw<ArgumentException>(() =>
			new TemplateSchema().Transform("cap", (value, _) => value)
		);
		Should.Throw<ArgumentException>(() =>
			new TemplateSchema().Text("who", "obj").Transform("obj", (value, _) => value)
		);
		Should.Throw<ArgumentOutOfRangeException>(() =>
			new TemplateSchema().Transform("t", -1, (value, _) => value)
		);
	}

	[Fact]
	public void FromJson()
	{
		TemplateSchema schema = TemplateSchema.FromJson(
			"""
			{ "slots": [
				{ "name": "target", "type": "text", "properties": ["obj"] },
				{ "name": "tired", "type": "flag" },
				{ "name": "mood", "type": "number", "min": 0, "max": 1 },
				{ "name": "tie", "type": "oneOf", "values": ["none", "lover"] }
			] }
			"""
		);
		TemplateValues values = new TemplateValues(schema)
			.Set("target", "Maren")
			.SetProperty("target", "obj", "her")
			.Set("tired", true)
			.Set("mood", 0.9)
			.Set("tie", "lover");
		Template template = Template.Parse(
			"{if tired and tie == \"lover\" and mood > 0.5}{target.obj.upper}{end}",
			schema
		);

		template.Render(values).ShouldBe("HER");

		Cases.Each(
			(string json) => Should.Throw<JsonException>(() => TemplateSchema.FromJson(json)),
			[
				"{",
				"[]",
				"{ \"slots\": 1 }",
				"{ \"slots\": [ { \"name\": \"a\" } ] }",
				"{ \"slots\": [ { \"name\": \"a\", \"type\": \"blob\" } ] }",
				"{ \"slots\": [ { \"name\": \"a\", \"type\": \"flag\", \"min\": 1 } ] }",
				"{ \"slots\": [], \"transforms\": [] }",
				"{ \"slots\": [ { \"name\": \"a\", \"type\": \"number\", \"min\": \"x\" } ] }",
				"{ \"slots\": [ { \"name\": \"a\", \"type\": \"text\", \"properties\": [1] } ] }",
			]
		);

		Should.Throw<ArgumentException>(() =>
			TemplateSchema.FromJson("{ \"slots\": [ { \"name\": \"if\", \"type\": \"flag\" } ] }")
		);
	}

	[Fact]
	public void Set()
	{
		Should
			.Throw<ArgumentException>(() =>
				TemplateKit.Values(TemplateKit.Schema()).Set("tagret", "x")
			)
			.Message.ShouldContain("Did you mean target?");
		Should
			.Throw<ArgumentException>(() =>
				TemplateKit.Values(TemplateKit.Schema()).Set("mood", "high")
			)
			.Message.ShouldContain("mood is a number");
		Should.Throw<ArgumentException>(() =>
			TemplateKit.Values(TemplateKit.Schema()).Set("tired", "yes")
		);
		Should.Throw<ArgumentOutOfRangeException>(() =>
			TemplateKit.Values(TemplateKit.Schema()).Set("mood", 1.5)
		);
		Should.Throw<ArgumentOutOfRangeException>(() =>
			TemplateKit.Values(TemplateKit.Schema()).Set("level", double.NaN)
		);
		Should
			.Throw<ArgumentException>(() =>
				TemplateKit.Values(TemplateKit.Schema()).Set("tie", "lvoer")
			)
			.Message.ShouldContain("none, friend, lover");
	}

	[Fact]
	public void SetProperty()
	{
		Should
			.Throw<ArgumentException>(() =>
				TemplateKit.Values(TemplateKit.Schema()).SetProperty("target", "gen", "x")
			)
			.Message.ShouldContain("obj, poss");
		Should.Throw<ArgumentException>(() =>
			TemplateKit.Values(TemplateKit.Schema()).SetProperty("name", "obj", "x")
		);
	}

	[Fact]
	public void Clear_ForgetsEveryValue()
	{
		TemplateSchema schema = TemplateKit.Schema();
		TemplateValues values = TemplateKit.Values(schema).Clear();

		Template.Parse("Hi{name}", schema).Render(values).ShouldBe("Hi");
	}
}
