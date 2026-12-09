using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests that the logic checks fire only when they should.</summary>
public sealed class TemplateLogicTests
{
	[Theory]
	[InlineData("{if tired}a{else if tired}b{end}", "T026")]
	[InlineData("{if tired}a{else if angry}b{else if tired}c{end}", "T026")]
	[InlineData("{if mood > 0.5}a{else if mood > 0.5}b{end}", "T026")]
	[InlineData("{if tired and not tired}a{end}", "T027")]
	[InlineData("{if angry and tired and not tired}a{end}", "T027")]
	[InlineData("{if not tired and tired}a{end}", "T027")]
	[InlineData("{if tired or not tired}a{end}", "T027")]
	[InlineData("{if (tired and angry) or not (tired and angry)}a{end}", "T027")]
	[InlineData("{if mood > 1}a{end}", "T028")]
	[InlineData("{if mood < 0}a{end}", "T028")]
	[InlineData("{if mood >= 0}a{end}", "T028")]
	[InlineData("{if mood <= 1}a{end}", "T028")]
	[InlineData("{if 1 < mood}a{end}", "T028")]
	[InlineData("{if mood == 1.5}a{end}", "T029")]
	[InlineData("{if mood < -3}a{end}", "T029")]
	[InlineData("{if mood != 2}a{end}", "T029")]
	public void Parse_WarnsWithExactlyThisCode(string text, string code) =>
		TemplateKit.Errors(text).Select(error => error.Code).ShouldBe([code]);

	[Theory]
	[InlineData("{if tired and not angry}a{end}")]
	[InlineData("{if tired or not angry}a{end}")]
	[InlineData("{if tired}a{else if angry}b{end}")]
	[InlineData("{if tired}{if tired}a{end}{end}")]
	[InlineData("{if mood > 0.5}a{else if mood > 0.4}b{end}")]
	[InlineData("{if mood > 0}a{end}")]
	[InlineData("{if mood < 1}a{end}")]
	[InlineData("{if mood == 0}a{end}")]
	[InlineData("{if level > 1000}a{end}")]
	public void Parse_DoesNotWarnAboutOrdinaryConditions(string text) =>
		TemplateKit.Errors(text).ShouldBeEmpty();

	[Fact]
	public void Parse_WarningsAreWarningsNotErrors() =>
		TemplateKit
			.Errors("{if tired and not tired}a{end}")[0]
			.Severity.ShouldBe(TemplateSeverity.Warning);

	[Fact]
	public void Parse_RangesUseOnlyTheDeclaredLimits()
	{
		TemplateSchema schema = new TemplateSchema().Number("lo", min: 0).Number("hi", max: 10);
		Template.TryParse(
			"{if lo < 0}a{end}{if hi > 10}b{end}{if lo > 5}c{end}",
			schema,
			out _,
			out IReadOnlyList<TemplateError> errors
		);

		errors.Select(error => error.Code).ShouldBe(["T028", "T028"]);
	}
}
