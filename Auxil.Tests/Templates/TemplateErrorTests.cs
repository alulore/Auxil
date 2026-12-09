using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests that every error and warning code is produced, with its place and suggestion.</summary>
public sealed class TemplateErrorTests
{
	[Theory]
	[InlineData("}", "T001", 1, 1, "unmatched }")]
	[InlineData("a\n{name}]", "T002", 2, 7, "unmatched ]")]
	[InlineData("{name", "T003", 1, 1, "missing }")]
	[InlineData("a {x|y", "T003", 1, 3, "missing }")]
	[InlineData("[{name}", "T004", 1, 1, "missing ] for the [ at line 1")]
	[InlineData("Hello {tagret}", "T005", 1, 8, "unknown slot {tagret}. Did you mean {target}?")]
	[InlineData("a\nb {tagret}", "T005", 2, 4, "Did you mean {target}?")]
	[InlineData("{name.suffix(zzz)}", "T005", 1, 14, "unknown slot {zzz}")]
	[InlineData("{if tagret}a{end}", "T005", 1, 5, "Did you mean {target}?")]
	[InlineData("Hello {name.upr}", "T006", 1, 12, "Did you mean \"upper\"?")]
	[InlineData("{target.ob}", "T006", 1, 8, "Did you mean \"obj\"?")]
	[InlineData("{}", "T007", 1, 2, "empty slot")]
	[InlineData("{name.}", "T007", 1, 6, "expected a property or transform name")]
	[InlineData("{target.obj(1)}", "T007", 1, 8, "property and takes no arguments")]
	[InlineData("{end foo}", "T007", 1, 1, "take nothing after them")]
	[InlineData("{name.suffix}", "T008", 1, 6, "takes 1 argument but got 0")]
	[InlineData("{name.upper(1)}", "T008", 1, 6, "takes 0 arguments but got 1")]
	[InlineData("{name.suffix(tired)}", "T009", 1, 14, "tired is a flag")]
	[InlineData("{name.suffix(1x)}", "T009", 1, 14, "is not a number")]
	[InlineData("{tired}", "T010", 1, 2, "tired is a flag")]
	[InlineData("{a|}", "T012", 1, 4, "empty option")]
	[InlineData("{|a}", "T012", 1, 2, "empty option")]
	[InlineData("a\n[ hello ]", "T013", 2, 1, "always be shown")]
	[InlineData("{else}", "T014", 1, 1, "{else} without {if}")]
	[InlineData("{else if tired}", "T014", 1, 1, "{else if} without {if}")]
	[InlineData("{end}", "T015", 1, 1, "{end} without {if}")]
	[InlineData("a\n{if tired}b", "T016", 2, 12, "missing {end} for {if} at line 2")]
	[InlineData("{if tired}a{else}b{else}c{end}", "T017", 1, 19, "{else} after {else}")]
	[InlineData("{if tired}a{else}b{else if angry}c{end}", "T017", 1, 19, "must come last")]
	[InlineData("{if tired}{end}", "T018", 1, 1, "is empty")]
	[InlineData("{if tired}a{else}{end}", "T018", 1, 12, "{else} is empty")]
	[InlineData("{if tired and}a{end}", "T019", 1, 14, "incomplete")]
	[InlineData("{if tired = 1}a{end}", "T019", 1, 11, "use ==")]
	[InlineData("{if (tired}a{end}", "T019", 1, 5, "missing )")]
	[InlineData("{if}", "T019", 1, 4, "condition is missing")]
	[InlineData("{if mood}a{end}", "T020", 1, 5, "mood is a number; compare it with a number")]
	[InlineData("{if tired == 1}a{end}", "T020", 1, 5, "tired is a flag")]
	[InlineData("{if name > \"x\"}a{end}", "T020", 1, 5, "name is text")]
	[InlineData(
		"{if mood > \"x\"}a{end}",
		"T020",
		1,
		5,
		"mood is a number; compare it with a number"
	)]
	[InlineData("{if 1 == 2}a{end}", "T020", 1, 5, "compare a slot with a value")]
	[InlineData(
		"{if tie == \"lvoer\"}a{end}",
		"T021",
		1,
		5,
		"tie == \"lvoer\", but tie is one of: none, friend, lover"
	)]
	[InlineData("{if tie != \"lvoer\"}a{end}", "T021", 1, 5, "Did you mean \"lover\"?")]
	[InlineData("{and}", "T022", 1, 2, "reserved word")]
	[InlineData("{name.suffix(if)}", "T022", 1, 14, "reserved word")]
	[InlineData(
		"{if tired}a{else if tired}b{end}",
		"T026",
		1,
		12,
		"repeats the condition from line 1"
	)]
	[InlineData("{if tired and not tired}a{end}", "T027", 1, 5, "can never be true")]
	[InlineData("{if tired or not tired}a{end}", "T027", 1, 5, "always true")]
	[InlineData(
		"{if mood > 1}a{end}",
		"T028",
		1,
		5,
		"mood > 1 can never be true: mood only goes from 0 to 1"
	)]
	[InlineData("{if mood >= 0}a{end}", "T028", 1, 5, "mood >= 0 is always true")]
	[InlineData("{if mood == 2}a{end}", "T029", 1, 5, "2 is outside the range of mood")]
	[InlineData("{>x}", "T030", 1, 1, "needs a TemplateLibrary")]
	public void TryParse_ReportsTheCodeWhereItHappens(
		string text,
		string code,
		int line,
		int column,
		string message
	)
	{
		TemplateError error = TemplateKit.Errors(text).First(found => found.Code == code);

		(error.Line, error.Column).ShouldBe((line, column));
		error.Message.ShouldContain(message);
	}

	[Fact]
	public void TryParse_DeepNestingGivesT034()
	{
		string text = string.Concat(Enumerable.Repeat("[ ", 200)) + "{name}";

		TemplateKit.Errors(text).Select(error => error.Code).ShouldContain("T034");
	}

	[Fact]
	public void TryParse_DeepNestedIfsGiveT034()
	{
		string text = string.Concat(Enumerable.Repeat("{if tired}", 200));

		TemplateKit.Errors(text).Select(error => error.Code).ShouldContain("T034");
	}

	[Fact]
	public void TryParse_DeepNestingIsReportedWhereItIsTooDeep()
	{
		string text = string.Concat(Enumerable.Repeat("[ ", 200)) + "{name}";

		TemplateError error = TemplateKit.Errors(text).First(found => found.Code == "T034");

		(error.Line, error.Column).ShouldBe((1, 81));
	}

	[Fact]
	public void TryParse_ConditionBodyWarningsAppearEvenWhenAnotherPartHasAnError() =>
		TemplateKit
			.Errors("{tagret}{if tired}{end}")
			.Select(error => error.Code)
			.ShouldBe(["T005", "T018"]);

	[Fact]
	public void TryParse_AFailedConditionDoesNotAlsoWarnAboutItsBody() =>
		TemplateKit.Errors("{if tagret}{end}").Select(error => error.Code).ShouldBe(["T005"]);

	[Fact]
	public void TryParse_SlotWithAnErrorStillCountsAsASlotInsideAnOptional() =>
		TemplateKit.Errors("[{tagret}]").Select(error => error.Code).ShouldBe(["T005"]);

	[Fact]
	public void TryParse_DeepNestedChoicesGiveT034()
	{
		string text =
			string.Concat(Enumerable.Repeat("{a|", 200))
			+ "x"
			+ string.Concat(Enumerable.Repeat("}", 200));

		TemplateKit.Errors(text).Select(error => error.Code).ShouldContain("T034");
	}

	[Fact]
	public void TryParse_ReportsEveryErrorNotOnlyTheFirst()
	{
		IReadOnlyList<TemplateError> errors = TemplateKit.Errors(
			"{tagret} {name.upr} {tired} {a|}"
		);

		errors.Select(error => error.Code).ShouldBe(["T005", "T006", "T010", "T012"]);
	}

	[Fact]
	public void Parse_ThrowsATemplateExceptionHoldingEveryError()
	{
		TemplateException exception = Should.Throw<TemplateException>(() =>
			Template.Parse("{tagret} {name.upr}", TemplateKit.Schema(), "greeting")
		);

		exception.Errors.Count.ShouldBe(2);
		exception.Message.ShouldContain("greeting:1:2: error T005");
	}

	[Fact]
	public void TryParse_ReturnsNoTemplateWhenThereAreErrorsAndNeverThrows()
	{
		bool ok = Template.TryParse("{", TemplateKit.Schema(), out Template? template, out _);

		(ok, template).ShouldBe((false, null));
	}

	[Fact]
	public void TryParse_WarningsDoNotStopTheTemplate()
	{
		bool ok = Template.TryParse(
			"{if mood > 1}a{end}",
			TemplateKit.Schema(),
			out Template? template,
			out IReadOnlyList<TemplateError> errors
		);

		(ok, template is null, errors[0].Severity).ShouldBe(
			(true, false, TemplateSeverity.Warning)
		);
	}

	[Fact]
	public void TryParse_SourceIsKeptOnErrors()
	{
		Template.TryParse(
			"{x}",
			TemplateKit.Schema(),
			out _,
			out IReadOnlyList<TemplateError> errors,
			"npc.json"
		);

		errors[0].Source.ShouldBe("npc.json");
	}

	[Fact]
	public void Error_ToStringShowsPlaceAndCode() =>
		TemplateKit
			.FirstError("{tagret}")
			.ToString()
			.ShouldBe("template:1:2: error T005: unknown slot {tagret}. Did you mean {target}?");

	[Theory]
	[InlineData("{target.obj}")]
	[InlineData("{name.suffix(\"x\")}")]
	[InlineData("{if tired and not angry}a{end}")]
	[InlineData("{if mood > 0.2 and mood < 0.8}a{end}")]
	[InlineData("{if mood <= 0.9}a{end}")]
	[InlineData("{if level > 100}a{end}")]
	[InlineData("{if tired}a{else if angry}b{else}c{end}")]
	[InlineData("{if tie == \"lover\"}a{end}")]
	[InlineData("{if name == \"\"}a{end}")]
	public void TryParse_ValidTemplatesHaveNoProblems(string text) =>
		TemplateKit.Errors(text).ShouldBeEmpty();
}
