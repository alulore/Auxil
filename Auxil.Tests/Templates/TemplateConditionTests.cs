using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests for {if}, {else if}, {else} and the expression language.</summary>
public sealed class TemplateConditionTests
{
	[Theory]
	[InlineData(false, "No")]
	[InlineData(true, "Yes")]
	public void Render_IfElse(bool tired, string expected) =>
		TemplateKit
			.Render("{if tired}yes{else}no{end}", values => values.Set("tired", tired))
			.ShouldBe(expected);

	[Theory]
	[InlineData(0.9, "High")]
	[InlineData(0.5, "Middle")]
	[InlineData(0.1, "Low")]
	public void Render_ElseIfChain(double mood, string expected) =>
		TemplateKit
			.Render("{if mood > 0.7}high{else if mood > 0.3}middle{else}low{end}", values =>
				values.Set("mood", mood)
			)
			.ShouldBe(expected);

	[Theory]
	[InlineData(false, false, "N")]
	[InlineData(true, false, "T")]
	[InlineData(true, true, "TA")]
	[InlineData(false, true, "N")]
	public void Render_NestedIfs(bool tired, bool angry, string expected) =>
		TemplateKit
			.Render("{if tired}{if angry}TA{else}T{end}{else}N{end}", values =>
				values.Set("tired", tired).Set("angry", angry)
			)
			.ShouldBe(expected);

	[Theory]
	[InlineData("mood == 0.5", "Y")]
	[InlineData("mood != 0.5", "N")]
	[InlineData("mood < 0.5", "N")]
	[InlineData("mood <= 0.5", "Y")]
	[InlineData("mood > 0.5", "N")]
	[InlineData("mood >= 0.5", "Y")]
	[InlineData("0.4 < mood", "Y")]
	[InlineData("level == 3", "Y")]
	[InlineData("level > mood", "Y")]
	[InlineData("level <= mood", "N")]
	[InlineData("level != level", "N")]
	[InlineData("level > -1", "Y")]
	[InlineData("tie == \"friend\"", "Y")]
	[InlineData("tie != \"friend\"", "N")]
	[InlineData("tie == \"lover\"", "N")]
	[InlineData("\"friend\" == tie", "Y")]
	[InlineData("name == \"Jory\"", "Y")]
	[InlineData("name != \"Jory\"", "N")]
	[InlineData("name == target", "N")]
	[InlineData("name != target", "Y")]
	[InlineData("name == \"\"", "N")]
	[InlineData("true", "Y")]
	[InlineData("false", "N")]
	public void Render_Comparisons(string condition, string expected) =>
		TemplateKit.Render($"{{if {condition}}}Y{{else}}N{{end}}").ShouldBe(expected);

	[Theory]
	[InlineData("tired and angry", true, false, "N")]
	[InlineData("tired or angry", true, false, "Y")]
	[InlineData("not tired", true, false, "N")]
	[InlineData("not not tired", true, false, "Y")]
	[InlineData("not tired and angry", false, true, "Y")]
	[InlineData("not (tired and angry)", true, true, "N")]
	[InlineData("tired or angry and angry", true, false, "Y")]
	[InlineData("(tired or angry) and angry", true, false, "N")]
	[InlineData("tired or not angry and not tired", false, false, "Y")]
	[InlineData("not tired or angry", false, false, "Y")]
	[InlineData("tired and mood > 0.2 or angry", true, false, "Y")]
	[InlineData("tired and mood > 0.9 or angry", true, false, "N")]
	public void Render_BooleanOperatorsAndPrecedence(
		string condition,
		bool tired,
		bool angry,
		string expected
	) =>
		TemplateKit
			.Render($"{{if {condition}}}Y{{else}}N{{end}}", values =>
				values.Set("tired", tired).Set("angry", angry)
			)
			.ShouldBe(expected);

	[Fact]
	public void Render_IfWithoutElseRendersNothingWhenFalse() =>
		TemplateKit.Render("A{if tired}B{end}C").ShouldBe("AC");

	[Fact]
	public void Render_QuotedBraceInConditionDoesNotEndTheTag() =>
		TemplateKit.Render("{if name == \"}\"}Y{else}N{end}").ShouldBe("N");

	[Fact]
	public void Render_ConditionsMayWrapOptionalsAndChoicesInBodies() =>
		TemplateKit
			.Render("{if tired}[{name}!]{else}[{target}?]{end}", values =>
				values.Set("tired", true)
			)
			.ShouldBe("Jory!");

	[Fact]
	public void Render_UnsetFlagIsFalseAndUnsetNumberCompareFalse()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("{if tired}T{else if mood > 0}M{else}E{end}", schema);

		template.Render(new TemplateValues(schema)).ShouldBe("E");
	}
}
