using System.Globalization;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests that every syntax feature renders the right text.</summary>
public sealed class TemplateRenderTests
{
	[Fact]
	public void Render()
	{
		Cases.Each(
			(string text, string expected) => TemplateKit.Render(text).ShouldBe(expected),
			[
				("Hello {name}", "Hello Jory"),
				("{name} greets {target}", "Jory greets Maren"),
				("{target.obj} and {target.poss}", "Her and her"),
				("{name.upper} {name.lower}", "JORY jory"),
				("{name.lower.cap}", "Jory"),
				("{name.suffix(\"-san\")}", "Jory-san"),
				("{name.suffix(target)}", "JoryMaren"),
				("{target.suffix(name)}", "MarenJory"),
				("{name.suffix(3)}", "Jory3"),
				("{name.suffix(\"a, b\")}", "Jorya, b"),
				("{name.exclaim.exclaim}", "Jory!!"),
				("{target.obj.upper}", "HER"),
				("mood {mood}, level {level}", "Mood 0.5, level 3"),
				("Grüße, {name}! 日本語 😀", "Grüße, Jory! 日本語 😀"),
				("😀 {name}", "😀 Jory"),
				("é {name}", "É Jory"),
				("{name.suffix(\"a|b\")}", "Jorya|b"),
				("{name.suffix(\"}\")}", "Jory}"),
				("{name.suffix(\"{\")}", "Jory{"),
				("{name.suffix( \"]\" )}", "Jory]"),
				("{name.suffix(\"a,b\")}", "Jorya,b"),
				("Get ’em", "Get ’em"),
				("‘quoted’ words", "‘Quoted’ words"),
			]
		);

		Cases.Each(
			(string text, string expected) => TemplateKit.RenderPlain(text).ShouldBe(expected),
			[
				("{{name}}", "{name}"),
				("a [[b]] c", "a [b] c"),
				("{{ and }}", "{ and }"),
				("{{{name}}}", "{Jory}"),
				("[[{name}]]", "[Jory]"),
			]
		);

		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("{x|{name.suffix(\"|\")}}", schema);

		template.ChoiceCount.ShouldBe(1);

		TemplateKit.Render("{name}", values => values.Set("name", "Zoë 😀")).ShouldBe("Zoë 😀");

		TemplateSchema schema2 = TemplateKit.Schema();
		Template template2 = Template.Parse("Hi {name}.", schema2);

		template2.Render(new TemplateValues(schema2)).ShouldBe("Hi.");

		TemplateSchema schema3 = TemplateKit.Schema();
		Template template3 = Template.Parse("Mood [{mood}]", schema3);

		template3.Render(new TemplateValues(schema3)).ShouldBe("Mood");

		string text2 = TemplateKit.Render(
			"{name} {if tired}yawns{else if mood > 0.7}laughs{else}waits{end} for {target}[ and {target.poss} friend]."
		);

		text2.ShouldBe("Jory waits for Maren and her friend.");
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

		Template template2 = Template.Parse("{name}", TemplateKit.Schema());
		TemplateValues other = new(TemplateKit.Schema());

		Should.Throw<ArgumentException>(() => template2.Render(other));

		TemplateSchema schema2 = new TemplateSchema().Text("w").Transform("nothing", ReturnsNull);
		TemplateValues values2 = new TemplateValues(schema2).Set("w", "x");

		Template.Parse("a{w.nothing}b", schema2).Render(values2).ShouldBe("Ab");

		TemplateSchema schema3 = new TemplateSchema()
			.Text("w")
			.Transform("twice", (value, _) => value + value);
		TemplateValues values3 = new TemplateValues(schema3).Set("w", "ha");

		Template.Parse("{w.twice}", schema3).Render(values3).ShouldBe("Haha");

		Template template3 = Template.Parse("{if mood > 1}x{end}", TemplateKit.Schema());

		template3.Warnings.Select(warning => warning.Code).ShouldBe(["T028"]);
	}

	[Fact]
	public void Render_BuiltInTransformsIgnoreCulture()
	{
		TemplateSchema schema = new TemplateSchema().Text("w");
		TemplateValues values = new TemplateValues(schema).Set("w", "title");
		Template template = Template.Parse("{w.upper}", schema);

		string upper = WithCulture("tr-TR", () => template.Render(values));

		upper.ShouldBe("TITLE");

		TemplateSchema schema2 = new TemplateSchema().Number("n");
		TemplateValues values2 = new TemplateValues(schema2).Set("n", 1.5);
		Template template2 = Template.Parse("{n}", schema2);

		string text = WithCulture("de-DE", () => template2.Render(values2));

		text.ShouldBe("1.5");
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
