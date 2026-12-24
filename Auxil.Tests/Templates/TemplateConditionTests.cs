using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests for {if}, {else if}, {else} and the expression language.</summary>
public sealed class TemplateConditionTests
{
	[Fact]
	public void Render()
	{
		Cases.Each(
			(bool tired, string expected) =>
				TemplateKit
					.Render("{if tired}yes{else}no{end}", values => values.Set("tired", tired))
					.ShouldBe(expected),
			[(false, "No"), (true, "Yes")]
		);

		Cases.Each(
			(double mood, string expected) =>
				TemplateKit
					.Render("{if mood > 0.7}high{else if mood > 0.3}middle{else}low{end}", values =>
						values.Set("mood", mood)
					)
					.ShouldBe(expected),
			[(0.9, "High"), (0.5, "Middle"), (0.1, "Low")]
		);

		Cases.Each(
			(bool tired, bool angry, string expected) =>
				TemplateKit
					.Render("{if tired}{if angry}TA{else}T{end}{else}N{end}", values =>
						values.Set("tired", tired).Set("angry", angry)
					)
					.ShouldBe(expected),
			[(false, false, "N"), (true, false, "T"), (true, true, "TA"), (false, true, "N")]
		);

		Cases.Each(
			(string condition, string expected) =>
				TemplateKit.Render($"{{if {condition}}}Y{{else}}N{{end}}").ShouldBe(expected),
			[
				("mood == 0.5", "Y"),
				("mood != 0.5", "N"),
				("mood < 0.5", "N"),
				("mood <= 0.5", "Y"),
				("mood > 0.5", "N"),
				("mood >= 0.5", "Y"),
				("0.4 < mood", "Y"),
				("level == 3", "Y"),
				("level > mood", "Y"),
				("level <= mood", "N"),
				("level != level", "N"),
				("level > -1", "Y"),
				("tie == \"friend\"", "Y"),
				("tie != \"friend\"", "N"),
				("tie == \"lover\"", "N"),
				("\"friend\" == tie", "Y"),
				("name == \"Jory\"", "Y"),
				("name != \"Jory\"", "N"),
				("name == target", "N"),
				("name != target", "Y"),
				("name == \"\"", "N"),
				("true", "Y"),
				("false", "N"),
			]
		);

		Cases.Each(
			(string condition, bool tired, bool angry, string expected) =>
				TemplateKit
					.Render($"{{if {condition}}}Y{{else}}N{{end}}", values =>
						values.Set("tired", tired).Set("angry", angry)
					)
					.ShouldBe(expected),
			[
				("tired and angry", true, false, "N"),
				("tired or angry", true, false, "Y"),
				("not tired", true, false, "N"),
				("not not tired", true, false, "Y"),
				("not tired and angry", false, true, "Y"),
				("not (tired and angry)", true, true, "N"),
				("tired or angry and angry", true, false, "Y"),
				("(tired or angry) and angry", true, false, "N"),
				("tired or not angry and not tired", false, false, "Y"),
				("not tired or angry", false, false, "Y"),
				("tired and mood > 0.2 or angry", true, false, "Y"),
				("tired and mood > 0.9 or angry", true, false, "N"),
			]
		);

		TemplateKit.Render("A{if tired}B{end}C").ShouldBe("AC");
		TemplateKit.Render("{if name == \"}\"}Y{else}N{end}").ShouldBe("N");
		TemplateKit
			.Render("{if tired}[{name}!]{else}[{target}?]{end}", values =>
				values.Set("tired", true)
			)
			.ShouldBe("Jory!");

		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("{if tired}T{else if mood > 0}M{else}E{end}", schema);

		template.Render(new TemplateValues(schema)).ShouldBe("E");
	}
}
