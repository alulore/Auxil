using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests that every error and warning code is produced, with its place and suggestion.</summary>
public sealed class TemplateErrorTests
{
	[Fact]
	public void TryParse()
	{
		Cases.Each(
			(string text, string code, int line, int column, string message) =>
			{
				TemplateError error = TemplateKit.Errors(text).First(found => found.Code == code);

				(error.Line, error.Column).ShouldBe((line, column));
				error.Message.ShouldContain(message);
			},
			[
				("}", "T001", 1, 1, "unmatched }"),
				("a\n{name}]", "T002", 2, 7, "unmatched ]"),
				("{name", "T003", 1, 1, "missing }"),
				("a {x|y", "T003", 1, 3, "missing }"),
				("[{name}", "T004", 1, 1, "missing ] for the [ at line 1"),
				("Hello {tagret}", "T005", 1, 8, "unknown slot {tagret}. Did you mean {target}?"),
				("a\nb {tagret}", "T005", 2, 4, "Did you mean {target}?"),
				("{name.suffix(zzz)}", "T005", 1, 14, "unknown slot {zzz}"),
				("{if tagret}a{end}", "T005", 1, 5, "Did you mean {target}?"),
				("Hello {name.upr}", "T006", 1, 12, "Did you mean \"upper\"?"),
				("{target.ob}", "T006", 1, 8, "Did you mean \"obj\"?"),
				("{}", "T007", 1, 2, "empty slot"),
				("{name.}", "T007", 1, 6, "expected a property or transform name"),
				("{target.obj(1)}", "T007", 1, 8, "property and takes no arguments"),
				("{end foo}", "T007", 1, 1, "take nothing after them"),
				("{name.suffix}", "T008", 1, 6, "takes 1 argument but got 0"),
				("{name.upper(1)}", "T008", 1, 6, "takes 0 arguments but got 1"),
				("{name.suffix(tired)}", "T009", 1, 14, "tired is a flag"),
				("{name.suffix(1x)}", "T009", 1, 14, "is not a number"),
				("{tired}", "T010", 1, 2, "tired is a flag"),
				("{a|}", "T012", 1, 4, "empty option"),
				("{|a}", "T012", 1, 2, "empty option"),
				("a\n[ hello ]", "T013", 2, 1, "always be shown"),
				("{else}", "T014", 1, 1, "{else} without {if}"),
				("{else if tired}", "T014", 1, 1, "{else if} without {if}"),
				("{end}", "T015", 1, 1, "{end} without {if}"),
				("a\n{if tired}b", "T016", 2, 12, "missing {end} for {if} at line 2"),
				("{if tired}a{else}b{else}c{end}", "T017", 1, 19, "{else} after {else}"),
				("{if tired}a{else}b{else if angry}c{end}", "T017", 1, 19, "must come last"),
				("{if tired}{end}", "T018", 1, 1, "is empty"),
				("{if tired}a{else}{end}", "T018", 1, 12, "{else} is empty"),
				("{if tired and}a{end}", "T019", 1, 14, "incomplete"),
				("{if tired = 1}a{end}", "T019", 1, 11, "use =="),
				("{if (tired}a{end}", "T019", 1, 5, "missing )"),
				("{if}", "T019", 1, 4, "condition is missing"),
				("{if mood}a{end}", "T020", 1, 5, "mood is a number; compare it with a number"),
				("{if tired == 1}a{end}", "T020", 1, 5, "tired is a flag"),
				("{if name > \"x\"}a{end}", "T020", 1, 5, "name is text"),
				(
					"{if mood > \"x\"}a{end}",
					"T020",
					1,
					5,
					"mood is a number; compare it with a number"
				),
				("{if 1 == 2}a{end}", "T020", 1, 5, "compare a slot with a value"),
				(
					"{if tie == \"lvoer\"}a{end}",
					"T021",
					1,
					5,
					"tie == \"lvoer\", but tie is one of: none, friend, lover"
				),
				("{if tie != \"lvoer\"}a{end}", "T021", 1, 5, "Did you mean \"lover\"?"),
				("{and}", "T022", 1, 2, "reserved word"),
				("{name.suffix(if)}", "T022", 1, 14, "reserved word"),
				(
					"{if tired}a{else if tired}b{end}",
					"T026",
					1,
					12,
					"repeats the condition from line 1"
				),
				("{if tired and not tired}a{end}", "T027", 1, 5, "can never be true"),
				("{if tired or not tired}a{end}", "T027", 1, 5, "always true"),
				(
					"{if mood > 1}a{end}",
					"T028",
					1,
					5,
					"mood > 1 can never be true: mood only goes from 0 to 1"
				),
				("{if mood >= 0}a{end}", "T028", 1, 5, "mood >= 0 is always true"),
				("{if mood == 2}a{end}", "T029", 1, 5, "2 is outside the range of mood"),
				("{>x}", "T030", 1, 1, "needs a TemplateLibrary"),
			]
		);

		string text2 = string.Concat(Enumerable.Repeat("[ ", 200)) + "{name}";

		TemplateKit.Errors(text2).Select(error => error.Code).ShouldContain("T034");

		string text3 = string.Concat(Enumerable.Repeat("{if tired}", 200));

		TemplateKit.Errors(text3).Select(error => error.Code).ShouldContain("T034");

		string text4 = string.Concat(Enumerable.Repeat("[ ", 200)) + "{name}";

		TemplateError error2 = TemplateKit.Errors(text4).First(found => found.Code == "T034");

		(error2.Line, error2.Column).ShouldBe((1, 81));

		TemplateKit
			.Errors("{tagret}{if tired}{end}")
			.Select(error => error.Code)
			.ShouldBe(["T005", "T018"]);
		TemplateKit.Errors("{if tagret}{end}").Select(error => error.Code).ShouldBe(["T005"]);
		TemplateKit.Errors("[{tagret}]").Select(error => error.Code).ShouldBe(["T005"]);

		IReadOnlyList<TemplateError> errors = TemplateKit.Errors(
			"{tagret} {name.upr} {tired} {a|}"
		);

		errors.Select(error => error.Code).ShouldBe(["T005", "T006", "T010", "T012"]);

		bool ok = Template.TryParse("{", TemplateKit.Schema(), out Template? template, out _);

		(ok, template).ShouldBe((false, null));

		bool ok2 = Template.TryParse(
			"{if mood > 1}a{end}",
			TemplateKit.Schema(),
			out Template? template2,
			out IReadOnlyList<TemplateError> errors2
		);

		(ok2, template2 is null, errors2[0].Severity).ShouldBe(
			(true, false, TemplateSeverity.Warning)
		);

		Template.TryParse(
			"{x}",
			TemplateKit.Schema(),
			out _,
			out IReadOnlyList<TemplateError> errors3,
			"npc.json"
		);

		errors3[0].Source.ShouldBe("npc.json");

		Cases.Each(
			(string text) => TemplateKit.Errors(text).ShouldBeEmpty(),
			[
				"{target.obj}",
				"{name.suffix(\"x\")}",
				"{if tired and not angry}a{end}",
				"{if mood > 0.2 and mood < 0.8}a{end}",
				"{if mood <= 0.9}a{end}",
				"{if level > 100}a{end}",
				"{if tired}a{else if angry}b{else}c{end}",
				"{if tie == \"lover\"}a{end}",
				"{if name == \"\"}a{end}",
			]
		);
	}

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
	public void Parse_ThrowsATemplateExceptionHoldingEveryError()
	{
		TemplateException exception = Should.Throw<TemplateException>(() =>
			Template.Parse("{tagret} {name.upr}", TemplateKit.Schema(), "greeting")
		);

		exception.Errors.Count.ShouldBe(2);
		exception.Message.ShouldContain("greeting:1:2: error T005");
	}

	[Fact]
	public void Error_ToStringShowsPlaceAndCode() =>
		TemplateKit
			.FirstError("{tagret}")
			.ToString()
			.ShouldBe("template:1:2: error T005: unknown slot {tagret}. Did you mean {target}?");
}
