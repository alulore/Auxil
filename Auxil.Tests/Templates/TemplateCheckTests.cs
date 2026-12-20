using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests that the render check finds planted bugs and reports the input that caused them.</summary>
public sealed class TemplateCheckTests
{
	private static readonly TemplateCheckOptions Quiet = new() { ReportEmptySlots = false };

	[Fact]
	public void Run_CleanTemplatesHaveNoIssues()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			("a", "Hello[ {name}]."),
			("b", "{if tired}Yawn{else}Wake{end}!"),
			("c", "{Grand|Lovely} day[ for {target}]")
		);

		issues.ShouldBeEmpty();
	}

	[Fact]
	public void Run_FindsATemplateThatRendersEmptyForOneFlagValue()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			("nap", "{if tired}He yawns.{end}")
		);

		TemplateCheckIssue issue = issues.Single();

		(issue.Template, issue.Code, issue.Input, issue.Count).ShouldBe(
			("nap", "C001", "tired=false", 1)
		);
		issue.Message.ShouldBe("the template renders empty");
	}

	[Fact]
	public void Run_ReportsTheInputThatTriggeredTheIssue()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			("mix", "{if tired and angry}Grr{else if tired}Yawn{else if angry}Hey{end}")
		);

		issues
			.Select(issue => (issue.Code, issue.Input))
			.ShouldBe([("C001", "tired=false, angry=false")]);
	}

	[Fact]
	public void Run_FindsAnUnreachedElseIfBranch()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			("dup", "A{if tired}x{else if tired}y{else}z{end}")
		);

		issues.Select(issue => issue.Code).ShouldBe(["C007"]);
		issues[0].Message.ShouldContain("else if tired");
	}

	[Fact]
	public void Run_FindsAnUnreachedElseBranch()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			("always", "A{if mood >= 0}x{else}y{end}")
		);

		issues.Select(issue => issue.Code).ShouldBe(["C007"]);
		issues[0].Message.ShouldContain("{else}");
	}

	[Fact]
	public void Run_NumberThresholdsReachEveryBranch()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			(
				"moods",
				"A{if mood > 0.7}hi{else if mood == 0.5}mid{else if mood <= 0.2}low{else}x{end}"
			)
		);

		issues.ShouldBeEmpty();
	}

	[Fact]
	public void Run_TextLiteralsAndOneOfValuesReachEveryBranch()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			(
				"who",
				"{if name == \"Jory\"}A{else if tie == \"lover\"}B{else if tie == \"none\"}C{else}D{end}"
			)
		);

		issues.ShouldBeEmpty();
	}

	[Fact]
	public void Run_FindsADoubleSpaceThatSurvivesTidy()
	{
		TemplateSchema schema = TemplateKit
			.Schema()
			.WithTidy(new TemplateTidy { CollapseSpaces = false });

		IReadOnlyList<TemplateCheckIssue> issues = Check(schema, ("sp", "Hello  there"));

		issues.Select(issue => issue.Code).ShouldBe(["C003"]);
	}

	[Fact]
	public void Run_FindsASpaceBeforeACommaAndADoubleComma()
	{
		TemplateSchema schema = TemplateKit.Schema().WithTidy(TemplateTidy.None);

		IReadOnlyList<TemplateCheckIssue> issues = Check(schema, ("p", "Hello , there,, you"));

		issues
			.Select(issue => issue.Message)
			.ShouldBe(["the output has a space before a comma", "the output has a double comma"]);
	}

	[Fact]
	public void Run_FindsALowercaseStartInOneChoiceOption()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema().WithTidy(new TemplateTidy { CapitalizeSentences = false }),
			("c", "{Hello|hi} there")
		);

		(issues.Single().Code, issues.Single().Input).ShouldBe(("C005", "choice#0=1"));
	}

	[Fact]
	public void Run_FindsARepeatedWord()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			("r", "Go to the the market")
		);

		issues.Single().Code.ShouldBe("C006");
		issues.Single().Message.ShouldContain("\"the\"");
	}

	[Fact]
	public void Run_FindsALeftoverBracketFromATransform()
	{
		TemplateSchema schema = TemplateKit.Schema().Transform("leak", (value, _) => value + "{");

		IReadOnlyList<TemplateCheckIssue> issues = Check(schema, ("l", "Hi{name.leak}"));

		issues.Select(issue => issue.Code).ShouldBe(["C002"]);
	}

	[Fact]
	public void Run_EscapedBracketsAreNotLeftovers()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			("e", "{{Note}} [[1]]")
		);

		issues.ShouldBeEmpty();
	}

	[Fact]
	public void Run_FindsAnEmptyTextSlotOutsideAnOptional()
	{
		TemplateLibrary library = new(TemplateKit.Schema());
		library.Add("hi", "Hello {name}, meet {target.obj}[ and {target}]");

		IReadOnlyList<TemplateCheckIssue> issues = TemplateCheck.Run(
			library,
			new TemplateCheckOptions { ReportEmptySlots = true }
		);

		issues
			.Select(issue => (issue.Code, issue.Input))
			.ShouldBe([("C008", "name=\"\""), ("C008", "target.obj=\"\"")]);
	}

	[Fact]
	public void Run_SeesThroughSnippets()
	{
		TemplateLibrary library = new(TemplateKit.Schema());
		library.Add("part", "{if tired}x{end}");
		library.Add("main", "{>part}");

		IReadOnlyList<TemplateCheckIssue> issues = TemplateCheck.Run(library, Quiet);

		issues
			.Select(issue => (issue.Template, issue.Code))
			.ShouldBe([("part", "C001"), ("main", "C001")]);
	}

	[Fact]
	public void Run_SkipsTemplatesWithErrors()
	{
		TemplateLibrary library = new(TemplateKit.Schema());
		library.Add("bad", "{tagret}");

		TemplateCheck.Run(library, Quiet).ShouldBeEmpty();
	}

	[Fact]
	public void Run_SamplesDeterministicallyBeyondTheCap()
	{
		TemplateSchema schema = new TemplateSchema()
			.Flag("a")
			.Flag("b")
			.Flag("c")
			.Flag("d")
			.Flag("e")
			.Flag("f");
		TemplateLibrary library = new(schema);
		library.Add("many", "{if a and b and c and d and e and f}x{end}");
		TemplateCheckOptions options = new() { MaxCombinations = 10 };

		IReadOnlyList<TemplateCheckIssue> first = TemplateCheck.Run(library, options);
		IReadOnlyList<TemplateCheckIssue> second = TemplateCheck.Run(library, options);

		first.ShouldBe(second);
	}

	[Fact]
	public void Run_DoesNotReportUnreachedBranchesWhenSampling()
	{
		TemplateSchema schema = new TemplateSchema()
			.Flag("a")
			.Flag("b")
			.Flag("c")
			.Flag("d")
			.Flag("e")
			.Flag("f");
		TemplateLibrary library = new(schema);
		library.Add("many", "A{if a and b and c and d and e and f}x{end}");

		IReadOnlyList<TemplateCheckIssue> issues = TemplateCheck.Run(
			library,
			new TemplateCheckOptions { MaxCombinations = 4 }
		);

		issues.ShouldBeEmpty();
	}

	[Fact]
	public void Run_CountsHowManyCombinationsShowedTheProblem()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			("nap", "{if tired and angry}A{end}")
		);

		issues.Single().Count.ShouldBe(3);
	}

	[Fact]
	public void Run_OnlyEnumeratesSlotsTheTemplateUses()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			("nap", "{if tired}A{end}")
		);

		issues.Single().Input.ShouldBe("tired=false");
	}

	[Fact]
	public void Run_NumberSlotAgainstNumberSlotReachesBothBranches()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			("n", "A{if level > mood}x{else}y{end}")
		);

		issues.ShouldBeEmpty();
	}

	[Fact]
	public void Run_OneOfAgainstTextSlotReachesTheEqualBranch()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			("n", "A{if tie == name}x{else}y{end}")
		);

		issues.ShouldBeEmpty();
	}

	[Fact]
	public void Run_TextSlotAgainstTextSlotReachesBothBranches()
	{
		IReadOnlyList<TemplateCheckIssue> issues = Check(
			TemplateKit.Schema(),
			("n", "A{if name == target}x{else}y{end}")
		);

		issues.ShouldBeEmpty();
	}

	[Fact]
	public void Library_SnippetChainsDeeperThanTheLimitGiveT039()
	{
		TemplateLibrary library = new(TemplateKit.Schema());
		library.Add("t0", "{name}");
		Chain(library, 1, 70);

		library.Validate().Select(error => error.Code).ShouldContain("T039");
	}

	[Fact]
	public void Library_SnippetChainsWithinTheLimitRender()
	{
		TemplateLibrary library = new(TemplateKit.Schema());
		library.Add("t0", "{name}");
		Chain(library, 1, 50);

		library.Get("t50").Render(TemplateKit.Values(library.Schema)).ShouldBe("Jory");
	}

	[Fact]
	public void Library_ExponentialSnippetsStopWithT039()
	{
		TemplateLibrary library = new(TemplateKit.Schema());
		library.Add("t0", "{name}");
		Double(library, 1, 18);

		library.Validate().Select(error => error.Code).ShouldContain("T039");
	}

	private static void Chain(TemplateLibrary library, int from, int to)
	{
		for (int i = from; i <= to; i++)
		{
			library.Add($"t{i}", $"{{>t{i - 1}}}");
		}
	}

	private static void Double(TemplateLibrary library, int from, int to)
	{
		for (int i = from; i <= to; i++)
		{
			library.Add($"t{i}", $"{{>t{i - 1}}}{{>t{i - 1}}}");
		}
	}

	[Fact]
	public void Issue_ToStringShowsTheInput() =>
		new TemplateCheckIssue("nap", "C001", "the template renders empty", "tired=false", "", 1)
			.ToString()
			.ShouldBe(
				"nap: C001: the template renders empty [input: tired=false] [output: \"\"] (1x)"
			);

	private static IReadOnlyList<TemplateCheckIssue> Check(
		TemplateSchema schema,
		params (string Name, string Text)[] templates
	)
	{
		TemplateLibrary library = new(schema);
		Fill(library, templates);

		return TemplateCheck.Run(library, Quiet);
	}

	private static void Fill(TemplateLibrary library, (string Name, string Text)[] templates)
	{
		foreach ((string name, string text) in templates)
		{
			library.Add(name, text);
		}
	}
}
