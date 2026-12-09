using System.Text.Json;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests for schema building, JSON loading and the values built against it.</summary>
public sealed class TemplateSchemaTests
{
	[Fact]
	public void Text_DuplicateSlotNameThrows() =>
		Should.Throw<ArgumentException>(() => new TemplateSchema().Text("a").Flag("a"));

	[Theory]
	[InlineData("if")]
	[InlineData("else")]
	[InlineData("end")]
	[InlineData("and")]
	[InlineData("or")]
	[InlineData("not")]
	[InlineData("true")]
	[InlineData("false")]
	public void Flag_KeywordNameThrows(string name) =>
		Should.Throw<ArgumentException>(() => new TemplateSchema().Flag(name));

	[Theory]
	[InlineData("")]
	[InlineData("1a")]
	[InlineData("a b")]
	[InlineData("a-b")]
	[InlineData("é")]
	public void Text_InvalidNameThrows(string name) =>
		Should.Throw<ArgumentException>(() => new TemplateSchema().Text(name));

	[Fact]
	public void OneOf_NoValuesThrows() =>
		Should.Throw<ArgumentException>(() => new TemplateSchema().OneOf("tie"));

	[Fact]
	public void OneOf_DuplicateValuesThrow() =>
		Should.Throw<ArgumentException>(() => new TemplateSchema().OneOf("tie", "a", "a"));

	[Fact]
	public void Number_MinAboveMaxThrows() =>
		Should.Throw<ArgumentException>(() => new TemplateSchema().Number("n", 2, 1));

	[Fact]
	public void Number_NonFiniteLimitThrows() =>
		Should.Throw<ArgumentException>(() => new TemplateSchema().Number("n", double.NaN));

	[Fact]
	public void Transform_DuplicateOrBuiltInNameThrows() =>
		Should.Throw<ArgumentException>(() =>
			new TemplateSchema().Transform("cap", (value, _) => value)
		);

	[Fact]
	public void Transform_SameNameAsAnExistingPropertyThrows() =>
		Should.Throw<ArgumentException>(() =>
			new TemplateSchema().Text("who", "obj").Transform("obj", (value, _) => value)
		);

	[Fact]
	public void Text_PropertySameNameAsAnExistingTransformThrows() =>
		Should.Throw<ArgumentException>(() => new TemplateSchema().Text("who", "upper"));

	[Fact]
	public void Text_DuplicatePropertyThrows() =>
		Should.Throw<ArgumentException>(() => new TemplateSchema().Text("who", "obj", "obj"));

	[Fact]
	public void Transform_NegativeArgCountThrows() =>
		Should.Throw<ArgumentOutOfRangeException>(() =>
			new TemplateSchema().Transform("t", -1, (value, _) => value)
		);

	[Fact]
	public void FromJson_BuildsEverySlotKind()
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
	}

	[Theory]
	[InlineData("{")]
	[InlineData("[]")]
	[InlineData("{ \"slots\": 1 }")]
	[InlineData("{ \"slots\": [ { \"name\": \"a\" } ] }")]
	[InlineData("{ \"slots\": [ { \"name\": \"a\", \"type\": \"blob\" } ] }")]
	[InlineData("{ \"slots\": [ { \"name\": \"a\", \"type\": \"flag\", \"min\": 1 } ] }")]
	[InlineData("{ \"slots\": [], \"transforms\": [] }")]
	[InlineData("{ \"slots\": [ { \"name\": \"a\", \"type\": \"number\", \"min\": \"x\" } ] }")]
	[InlineData("{ \"slots\": [ { \"name\": \"a\", \"type\": \"text\", \"properties\": [1] } ] }")]
	public void FromJson_BadSchemaThrowsJsonException(string json) =>
		Should.Throw<JsonException>(() => TemplateSchema.FromJson(json));

	[Fact]
	public void FromJson_NameClashThrowsArgumentException() =>
		Should.Throw<ArgumentException>(() =>
			TemplateSchema.FromJson("{ \"slots\": [ { \"name\": \"if\", \"type\": \"flag\" } ] }")
		);

	[Fact]
	public void Set_UndeclaredNameThrowsWithSuggestion() =>
		Should
			.Throw<ArgumentException>(() =>
				TemplateKit.Values(TemplateKit.Schema()).Set("tagret", "x")
			)
			.Message.ShouldContain("Did you mean target?");

	[Fact]
	public void Set_WrongTypeThrows() =>
		Should
			.Throw<ArgumentException>(() =>
				TemplateKit.Values(TemplateKit.Schema()).Set("mood", "high")
			)
			.Message.ShouldContain("mood is a number");

	[Fact]
	public void Set_FlagWithTextThrows() =>
		Should.Throw<ArgumentException>(() =>
			TemplateKit.Values(TemplateKit.Schema()).Set("tired", "yes")
		);

	[Fact]
	public void Set_NumberOutOfRangeThrows() =>
		Should.Throw<ArgumentOutOfRangeException>(() =>
			TemplateKit.Values(TemplateKit.Schema()).Set("mood", 1.5)
		);

	[Fact]
	public void Set_NotANumberThrows() =>
		Should.Throw<ArgumentOutOfRangeException>(() =>
			TemplateKit.Values(TemplateKit.Schema()).Set("level", double.NaN)
		);

	[Fact]
	public void Set_UndeclaredOneOfValueThrows() =>
		Should
			.Throw<ArgumentException>(() =>
				TemplateKit.Values(TemplateKit.Schema()).Set("tie", "lvoer")
			)
			.Message.ShouldContain("none, friend, lover");

	[Fact]
	public void SetProperty_UndeclaredPropertyThrows() =>
		Should
			.Throw<ArgumentException>(() =>
				TemplateKit.Values(TemplateKit.Schema()).SetProperty("target", "gen", "x")
			)
			.Message.ShouldContain("obj, poss");

	[Fact]
	public void SetProperty_OnSlotWithoutPropertiesThrows() =>
		Should.Throw<ArgumentException>(() =>
			TemplateKit.Values(TemplateKit.Schema()).SetProperty("name", "obj", "x")
		);

	[Fact]
	public void Clear_ForgetsEveryValue()
	{
		TemplateSchema schema = TemplateKit.Schema();
		TemplateValues values = TemplateKit.Values(schema).Clear();

		Template.Parse("Hi{name}", schema).Render(values).ShouldBe("Hi");
	}
}
