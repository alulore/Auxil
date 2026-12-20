using System.Globalization;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests that every syntax feature renders the right text.</summary>
public sealed class TemplateRenderTests
{
	[Theory]
	[InlineData("Hello {name}", "Hello Jory")]
	[InlineData("{name} greets {target}", "Jory greets Maren")]
	[InlineData("{target.obj} and {target.poss}", "Her and her")]
	[InlineData("{name.upper} {name.lower}", "JORY jory")]
	[InlineData("{name.lower.cap}", "Jory")]
	[InlineData("{name.suffix(\"-san\")}", "Jory-san")]
	[InlineData("{name.suffix(target)}", "JoryMaren")]
	[InlineData("{target.suffix(name)}", "MarenJory")]
	[InlineData("{name.suffix(3)}", "Jory3")]
	[InlineData("{name.suffix(\"a, b\")}", "Jorya, b")]
	[InlineData("{name.exclaim.exclaim}", "Jory!!")]
	[InlineData("{target.obj.upper}", "HER")]
	[InlineData("mood {mood}, level {level}", "Mood 0.5, level 3")]
	public void Render_Slots(string text, string expected) =>
		TemplateKit.Render(text).ShouldBe(expected);

	[Theory]
	[InlineData("{{name}}", "{name}")]
	[InlineData("a [[b]] c", "a [b] c")]
	[InlineData("{{ and }}", "{ and }")]
	[InlineData("{{{name}}}", "{Jory}")]
	[InlineData("[[{name}]]", "[Jory]")]
	public void Render_Escapes(string text, string expected) =>
		TemplateKit.RenderPlain(text).ShouldBe(expected);

	[Theory]
	[InlineData("Grüße, {name}! 日本語 😀", "Grüße, Jory! 日本語 😀")]
	[InlineData("😀 {name}", "😀 Jory")]
	[InlineData("é {name}", "É Jory")]
	public void Render_UnicodePassesThrough(string text, string expected) =>
		TemplateKit.Render(text).ShouldBe(expected);

	[Theory]
	[InlineData("{name.suffix(\"a|b\")}", "Jorya|b")]
	[InlineData("{name.suffix(\"}\")}", "Jory}")]
	[InlineData("{name.suffix(\"{\")}", "Jory{")]
	[InlineData("{name.suffix( \"]\" )}", "Jory]")]
	[InlineData("{name.suffix(\"a,b\")}", "Jorya,b")]
	public void Render_QuotedArgumentsMayHoldSyntaxCharacters(string text, string expected) =>
		TemplateKit.Render(text).ShouldBe(expected);

	[Fact]
	public void Render_QuotedPipeInsideAChoiceOptionIsNotAnotherOption()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("{x|{name.suffix(\"|\")}}", schema);

		template.ChoiceCount.ShouldBe(1);
	}

	[Theory]
	[InlineData("Get ’em", "Get ’em")]
	[InlineData("‘quoted’ words", "‘Quoted’ words")]
	public void Render_TypographicApostrophesAreNotBrackets(string text, string expected) =>
		TemplateKit.Render(text).ShouldBe(expected);

	[Fact]
	public void Render_UnicodeValuesPassThrough() =>
		TemplateKit.Render("{name}", values => values.Set("name", "Zoë 😀")).ShouldBe("Zoë 😀");

	[Fact]
	public void Render_MissingValueRendersEmptyWithoutThrowing()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("Hi {name}.", schema);

		template.Render(new TemplateValues(schema)).ShouldBe("Hi.");
	}

	[Fact]
	public void Render_MissingNumberRendersEmpty()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("Mood [{mood}]", schema);

		template.Render(new TemplateValues(schema)).ShouldBe("Mood");
	}

	[Fact]
	public void Render_ValuesCanBeReused()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("{name}", schema);
		TemplateValues values = new(schema);

		string first = template.Render(values.Set("name", "Ada"));
		string second = template.Render(values.Set("name", "Bo"));

		(first, second).ShouldBe(("Ada", "Bo"));
	}

	[Fact]
	public void Render_ValuesFromAnotherSchemaThrow()
	{
		Template template = Template.Parse("{name}", TemplateKit.Schema());
		TemplateValues other = new(TemplateKit.Schema());

		Should.Throw<ArgumentException>(() => template.Render(other));
	}

	[Fact]
	public void Render_NullFromAUserTransformIsEmptyText()
	{
		TemplateSchema schema = new TemplateSchema().Text("w").Transform("nothing", ReturnsNull);
		TemplateValues values = new TemplateValues(schema).Set("w", "x");

		Template.Parse("a{w.nothing}b", schema).Render(values).ShouldBe("Ab");
	}

	[Fact]
	public void Render_UserTransformRuns()
	{
		TemplateSchema schema = new TemplateSchema()
			.Text("w")
			.Transform("twice", (value, _) => value + value);
		TemplateValues values = new TemplateValues(schema).Set("w", "ha");

		Template.Parse("{w.twice}", schema).Render(values).ShouldBe("Haha");
	}

	[Fact]
	public void Render_BuiltInTransformsIgnoreCulture()
	{
		TemplateSchema schema = new TemplateSchema().Text("w");
		TemplateValues values = new TemplateValues(schema).Set("w", "title");
		Template template = Template.Parse("{w.upper}", schema);

		string upper = WithCulture("tr-TR", () => template.Render(values));

		upper.ShouldBe("TITLE");
	}

	[Fact]
	public void Render_NumbersUseInvariantCulture()
	{
		TemplateSchema schema = new TemplateSchema().Number("n");
		TemplateValues values = new TemplateValues(schema).Set("n", 1.5);
		Template template = Template.Parse("{n}", schema);

		string text = WithCulture("de-DE", () => template.Render(values));

		text.ShouldBe("1.5");
	}

	[Fact]
	public void Render_Golden()
	{
		string text = TemplateKit.Render(
			"{name} {if tired}yawns{else if mood > 0.7}laughs{else}waits{end} for {target}[ and {target.poss} friend]."
		);

		text.ShouldBe("Jory waits for Maren and her friend.");
	}

	[Fact]
	public void Render_WarningsAreKeptOnTheTemplate()
	{
		Template template = Template.Parse("{if mood > 1}x{end}", TemplateKit.Schema());

		template.Warnings.Select(warning => warning.Code).ShouldBe(["T028"]);
	}

	private static string ReturnsNull(string value, ReadOnlySpan<string> args) =>
#pragma warning disable CS8603 // returning null is exactly what the test feeds the engine
		default;
#pragma warning restore CS8603

	private static string WithCulture(string name, Func<string> action)
	{
		CultureInfo before = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = new CultureInfo(name);

		try
		{
			return action();
		}
		finally
		{
			CultureInfo.CurrentCulture = before;
		}
	}
}
