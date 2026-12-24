using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests that the logic checks fire only when they should.</summary>
public sealed class TemplateLogicTests
{
	[Fact]
	public void Parse()
	{
		Cases.Each(
			(string text, string code) =>
				TemplateKit.Errors(text).Select(error => error.Code).ShouldBe([code]),
			[
				("{if tired}a{else if tired}b{end}", "T026"),
				("{if tired}a{else if angry}b{else if tired}c{end}", "T026"),
				("{if mood > 0.5}a{else if mood > 0.5}b{end}", "T026"),
				("{if tired and not tired}a{end}", "T027"),
				("{if angry and tired and not tired}a{end}", "T027"),
				("{if not tired and tired}a{end}", "T027"),
				("{if tired or not tired}a{end}", "T027"),
				("{if (tired and angry) or not (tired and angry)}a{end}", "T027"),
				("{if mood > 1}a{end}", "T028"),
				("{if mood < 0}a{end}", "T028"),
				("{if mood >= 0}a{end}", "T028"),
				("{if mood <= 1}a{end}", "T028"),
				("{if 1 < mood}a{end}", "T028"),
				("{if mood == 1.5}a{end}", "T029"),
				("{if mood < -3}a{end}", "T029"),
				("{if mood != 2}a{end}", "T029"),
			]
		);

		Cases.Each(
			(string text) => TemplateKit.Errors(text).ShouldBeEmpty(),
			[
				"{if tired and not angry}a{end}",
				"{if tired or not angry}a{end}",
				"{if tired}a{else if angry}b{end}",
				"{if tired}{if tired}a{end}{end}",
				"{if mood > 0.5}a{else if mood > 0.4}b{end}",
				"{if mood > 0}a{end}",
				"{if mood < 1}a{end}",
				"{if mood == 0}a{end}",
				"{if level > 1000}a{end}",
			]
		);

		TemplateKit
			.Errors("{if tired and not tired}a{end}")[0]
			.Severity.ShouldBe(TemplateSeverity.Warning);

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
