using Auxil.Randomness;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests for the template library, snippets and validation.</summary>
public sealed class TemplateLibraryTests
{
	private static readonly string[] Golden =
	[
		"Fine day, Jory, you look tired.",
		"Lovely day, Jory, you look tired.",
		"Fine day, Jory, you look tired.",
		"Lovely day, Jory, you look tired.",
	];

	[Fact]
	public void Get_InsertsSnippets()
	{
		TemplateLibrary library = Library(
			("greet", "hello {name}"),
			("main", "{>greet}, how are you?")
		);

		string text = library.Get("main").Render(TemplateKit.Values(library.Schema));

		text.ShouldBe("Hello Jory, how are you?");
	}

	[Fact]
	public void Get_SnippetsCanNest()
	{
		TemplateLibrary library = Library(("a", "[{name}]"), ("b", "<{>a}>"), ("c", "x {>b} y"));

		library.Get("c").Render(TemplateKit.Values(library.Schema)).ShouldBe("X <Jory> y");
	}

	[Fact]
	public void Get_SnippetInsideAnOptionalCountsItsSlots()
	{
		TemplateLibrary library = Library(("who", "{name}"), ("main", "Hi[ {>who}]"));

		string text = library
			.Get("main")
			.Render(TemplateKit.Values(library.Schema).Set("name", ""));

		text.ShouldBe("Hi");
	}

	[Fact]
	public void Get_SnippetChoicesCountAndUseTheOuterBagKey()
	{
		TemplateLibrary library = Library(("hey", "{Hi|Hey}"), ("main", "{>hey} {A|B}"));
		BagSet<string, int> bags = new(new Seed(1));

		Template template = library.Get("main");
		template.Render(TemplateKit.Values(library.Schema), bags);

		(template.ChoiceCount, bags.Contains("main#0"), bags.Contains("main#1")).ShouldBe(
			(2, true, true)
		);
	}

	[Fact]
	public void Add_CollectsErrorsWithTheTemplateNameAndDoesNotThrow()
	{
		TemplateLibrary library = Library(("bad", "Hello {tagret}\n{if}"));

		library
			.Errors.Select(error => (error.Source, error.Code))
			.ShouldBe([("bad", "T005"), ("bad", "T019"), ("bad", "T016")]);
	}

	[Fact]
	public void Add_InvalidNameGivesT037()
	{
		TemplateLibrary library = Library(("1 bad", "x"));

		library.Errors.Select(error => error.Code).ShouldBe(["T037"]);
	}

	[Fact]
	public void Add_DuplicateNameGivesT038()
	{
		TemplateLibrary library = Library(("a", "x"), ("a", "y"));

		library.Errors.Select(error => error.Code).ShouldBe(["T038"]);
	}

	[Fact]
	public void Validate_UnknownSnippetGivesT023WithSuggestion()
	{
		TemplateLibrary library = Library(("welcome", "hi"), ("main", "a\nb {>wlecome}"));

		TemplateError error = library.Validate().First(found => found.Code == "T023");

		(error.Source, error.Line, error.Column).ShouldBe(("main", 2, 3));
		error.Message.ShouldContain("{>wlecome}");
		error.Message.ShouldContain("Did you mean {>welcome}?");
	}

	[Fact]
	public void Validate_CycleGivesT024Once()
	{
		TemplateLibrary library = Library(("a", "x {>b}"), ("b", "y {>a}"), ("c", "{>a}"));

		IReadOnlyList<TemplateError> errors = library.Validate();

		errors
			.Where(error => error.Code == "T024")
			.Select(error => error.Message)
			.ShouldBe(["snippets form a cycle: a -> b -> a"]);
	}

	[Fact]
	public void Validate_SelfCycleGivesT024()
	{
		TemplateLibrary library = Library(("a", "x {>a}"));

		library.Validate().Select(error => error.Code).ShouldBe(["T024"]);
	}

	[Fact]
	public void Validate_TemplateUsingABrokenSnippetGivesT036()
	{
		TemplateLibrary library = Library(("bad", "{tagret}"), ("main", "{>bad}"));

		library.Validate().Select(error => error.Code).ShouldBe(["T005", "T036"]);
	}

	[Fact]
	public void Validate_UnusedSchemaSlotsGiveWarningT025()
	{
		TemplateLibrary library = Library(("main", "{name} {target}"));

		IReadOnlyList<TemplateError> warnings =
		[
			.. library.Validate().Where(error => error.Code == "T025"),
		];

		warnings.Select(error => error.Severity).Distinct().ShouldBe([TemplateSeverity.Warning]);
		warnings
			.Select(error => error.Message)
			.ShouldContain("the schema slot level is not used by any template");
	}

	[Fact]
	public void Validate_SlotUsedOnlyInASnippetIsUsed()
	{
		TemplateLibrary library = Library(("part", "{level}"), ("main", "{>part}"));

		library
			.Validate()
			.Select(error => error.Message)
			.ShouldNotContain("the schema slot level is not used by any template");
	}

	[Fact]
	public void Validate_SlotUsedInAConditionOrArgumentIsUsed()
	{
		TemplateLibrary library = Library(("main", "{if mood > 0}{name.suffix(target)}{end}"));

		library
			.Validate()
			.Select(error => error.Message)
			.ShouldNotContain("the schema slot mood is not used by any template");
	}

	[Theory]
	[InlineData("{if tie in [friend, lover]}close{end}", "tie")]
	[InlineData("{if tie not in [friend, lover]}far{end}", "tie")]
	[InlineData("{if level in [1, 3]}odd{end}", "level")]
	public void Validate_SlotUsedOnlyInAnInListIsUsed(string text, string slot)
	{
		TemplateLibrary library = Library(("main", text));

		library
			.Validate()
			.Select(error => error.Message)
			.ShouldNotContain($"the schema slot {slot} is not used by any template");
	}

	[Fact]
	public void Get_UnknownNameThrowsWithSuggestion()
	{
		TemplateLibrary library = Library(("welcome", "hi"));

		Should
			.Throw<KeyNotFoundException>(() => library.Get("welcom"))
			.Message.ShouldContain("Did you mean welcome?");
	}

	[Fact]
	public void Get_BrokenTemplateThrowsItsErrors()
	{
		TemplateLibrary library = Library(("bad", "{tagret} {name.upr}"));

		Should.Throw<TemplateException>(() => library.Get("bad")).Errors.Count.ShouldBe(2);
	}

	[Fact]
	public void Get_ValidatesByItselfAfterMoreTemplatesAreAdded()
	{
		TemplateLibrary library = Library(("main", "{>part}"));
		library.Validate().Select(error => error.Code).ShouldContain("T023");

		library.Add("part", "{name}");

		library.Get("main").Render(TemplateKit.Values(library.Schema)).ShouldBe("Jory");
	}

	[Fact]
	public void Get_WarningsOfSingleTemplatesAreKept()
	{
		TemplateLibrary library = Library(("main", "{if mood > 1}a{end}"));

		library.Get("main").Warnings.Select(warning => warning.Code).ShouldBe(["T028"]);
	}

	[Fact]
	public void Validate_CycleIsReportedWhereItCloses()
	{
		TemplateLibrary library = Library(("a", "x {>b}"), ("b", "y {>a}"));

		TemplateError error = library.Validate().Single(found => found.Code == "T024");

		(error.Source, error.Line, error.Column).ShouldBe(("b", 1, 3));
	}

	[Fact]
	public void Validate_BrokenSnippetIsReportedWhereItIsUsed()
	{
		TemplateLibrary library = Library(("bad", "{tagret}"), ("main", "a\n{>bad}"));

		TemplateError error = library.Validate().Single(found => found.Code == "T036");

		(error.Source, error.Line, error.Column).ShouldBe(("main", 2, 1));
	}

	[Fact]
	public void Validate_ExponentialCyclesAreRejectedQuickly()
	{
		TemplateLibrary library = Library(("a", "{>b}{>b}"), ("b", "{>a}{>a}"));

		library.Validate().Select(error => error.Code).ShouldBe(["T024"]);
	}

	[Fact]
	public void Validate_OptionalHiddenByAnotherErrorIsStillReported()
	{
		TemplateLibrary library = Library(("bad", "{tagret} [ hello ]"));

		library.Validate().Select(error => error.Code).ShouldBe(["T005", "T013"]);
	}

	[Fact]
	public void Validate_OptionalWithAnUnknownSnippetIsNotCalledSlotless()
	{
		TemplateLibrary library = Library(("main", "[{>nothing}]"));

		library.Validate().Select(error => error.Code).ShouldBe(["T023"]);
	}

	[Fact]
	public void Validate_UnusedSlotsAreNotReportedWhileTheLibraryHasErrors()
	{
		TemplateLibrary library = Library(("bad", "{tagret}"), ("ok", "{name}"));

		library.Validate().Select(error => error.Code).ShouldBe(["T005"]);
	}

	[Fact]
	public void Get_GoldenThroughASnippetWithSeededDice()
	{
		TemplateLibrary library = Library(
			("day", "{Grand|Lovely|Fine} day"),
			("main", "{>day}, {name}{if tired}, you look tired{end}.")
		);
		Dice dice = new(new Seed(2026));
		Template template = library.Get("main");
		TemplateValues values = TemplateKit.Values(library.Schema).Set("tired", true);

		string[] texts = [.. Enumerable.Range(0, 4).Select(_ => template.Render(values, dice))];

		texts.ShouldBe(Golden);
	}

	[Fact]
	public void Names_ListsTemplatesInOrder()
	{
		TemplateLibrary library = Library(("b", "x"), ("a", "y"));

		library.Names.ShouldBe(["b", "a"]);
	}

	[Fact]
	public void Validate_OptionalWithOnlyASnippetWithoutSlotsGivesT013()
	{
		TemplateLibrary library = Library(("plain", "hello"), ("main", "[{>plain}]"));

		library.Validate().Select(error => error.Code).ShouldContain("T013");
	}

	private static TemplateLibrary Library(params (string Name, string Text)[] templates)
	{
		TemplateLibrary library = new(TemplateKit.Schema());
		Fill(library, templates);

		return library;
	}

	private static void Fill(TemplateLibrary library, (string Name, string Text)[] templates)
	{
		foreach ((string name, string text) in templates)
		{
			library.Add(name, text);
		}
	}
}
