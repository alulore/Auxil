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
	public void Get()
	{
		TemplateLibrary library = Library(
			("greet", "hello {name}"),
			("main", "{>greet}, how are you?")
		);

		string text = library.Get("main").Render(TemplateKit.Values(library.Schema));

		text.ShouldBe("Hello Jory, how are you?");

		TemplateLibrary library2 = Library(("a", "[{name}]"), ("b", "<{>a}>"), ("c", "x {>b} y"));

		library2.Get("c").Render(TemplateKit.Values(library2.Schema)).ShouldBe("X <Jory> y");

		TemplateLibrary library3 = Library(("who", "{name}"), ("main", "Hi[ {>who}]"));

		string text2 = library3
			.Get("main")
			.Render(TemplateKit.Values(library3.Schema).Set("name", ""));

		text2.ShouldBe("Hi");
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

		TemplateLibrary library2 = Library(("welcome", "hi"));

		Should
			.Throw<KeyNotFoundException>(() => library2.Get("welcom"))
			.Message.ShouldContain("Did you mean welcome?");

		TemplateLibrary library3 = Library(("bad", "{tagret} {name.upr}"));

		Should.Throw<TemplateException>(() => library3.Get("bad")).Errors.Count.ShouldBe(2);
	}

	[Fact]
	public void Add()
	{
		TemplateLibrary library = Library(("bad", "Hello {tagret}\n{if}"));

		library
			.Errors.Select(error => (error.Source, error.Code))
			.ShouldBe([("bad", "T005"), ("bad", "T019"), ("bad", "T016")]);

		TemplateLibrary library2 = Library(("1 bad", "x"));

		library2.Errors.Select(error => error.Code).ShouldBe(["T037"]);

		TemplateLibrary library3 = Library(("a", "x"), ("a", "y"));

		library3.Errors.Select(error => error.Code).ShouldBe(["T038"]);
	}

	[Fact]
	public void Validate()
	{
		TemplateLibrary library = Library(("welcome", "hi"), ("main", "a\nb {>wlecome}"));

		TemplateError error = library.Validate().First(found => found.Code == "T023");

		(error.Source, error.Line, error.Column).ShouldBe(("main", 2, 3));
		error.Message.ShouldContain("{>wlecome}");
		error.Message.ShouldContain("Did you mean {>welcome}?");

		TemplateLibrary library2 = Library(("a", "x {>b}"), ("b", "y {>a}"), ("c", "{>a}"));

		IReadOnlyList<TemplateError> errors = library2.Validate();

		errors
			.Where(error2 => error2.Code == "T024")
			.Select(error2 => error2.Message)
			.ShouldBe(["snippets form a cycle: a -> b -> a"]);

		TemplateLibrary library3 = Library(("a", "x {>a}"));

		library3.Validate().Select(error3 => error3.Code).ShouldBe(["T024"]);

		Cases.Each(
			(string text, string slot) =>
			{
				TemplateLibrary library4 = Library(("main", text));

				library4
					.Validate()
					.Select(error2 => error2.Message)
					.ShouldNotContain($"the schema slot {slot} is not used by any template");
			},
			[
				("{if tie in [friend, lover]}close{end}", "tie"),
				("{if tie not in [friend, lover]}far{end}", "tie"),
				("{if level in [1, 3]}odd{end}", "level"),
			]
		);
	}

	[Fact]
	public void Validate_TemplateUsingABrokenSnippetGivesT036()
	{
		TemplateLibrary library = Library(("bad", "{tagret}"), ("main", "{>bad}"));

		library.Validate().Select(error => error.Code).ShouldBe(["T005", "T036"]);

		TemplateLibrary library2 = Library(("main", "{name} {target}"));

		IReadOnlyList<TemplateError> warnings =
		[
			.. library2.Validate().Where(error => error.Code == "T025"),
		];

		warnings.Select(error => error.Severity).Distinct().ShouldBe([TemplateSeverity.Warning]);
		warnings
			.Select(error => error.Message)
			.ShouldContain("the schema slot level is not used by any template");

		TemplateLibrary library3 = Library(("part", "{level}"), ("main", "{>part}"));

		library3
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

		TemplateLibrary library2 = Library(("a", "x {>b}"), ("b", "y {>a}"));

		TemplateError error2 = library2.Validate().Single(found => found.Code == "T024");

		(error2.Source, error2.Line, error2.Column).ShouldBe(("b", 1, 3));

		TemplateLibrary library3 = Library(("bad", "{tagret}"), ("main", "a\n{>bad}"));

		TemplateError error3 = library3.Validate().Single(found => found.Code == "T036");

		(error3.Source, error3.Line, error3.Column).ShouldBe(("main", 2, 1));
	}

	[Fact]
	public void Get_ValidatesByItselfAfterMoreTemplatesAreAdded()
	{
		TemplateLibrary library = Library(("main", "{>part}"));
		library.Validate().Select(error => error.Code).ShouldContain("T023");

		library.Add("part", "{name}");

		library.Get("main").Render(TemplateKit.Values(library.Schema)).ShouldBe("Jory");

		TemplateLibrary library2 = Library(("main", "{if mood > 1}a{end}"));

		library2.Get("main").Warnings.Select(warning => warning.Code).ShouldBe(["T028"]);

		TemplateLibrary library3 = Library(
			("day", "{Grand|Lovely|Fine} day"),
			("main", "{>day}, {name}{if tired}, you look tired{end}.")
		);
		Dice dice = new(new Seed(2026));
		Template template = library3.Get("main");
		TemplateValues values = TemplateKit.Values(library3.Schema).Set("tired", true);

		string[] texts = [.. Enumerable.Range(0, 4).Select(_ => template.Render(values, dice))];

		texts.ShouldBe(Golden);
	}

	[Fact]
	public void Validate_ExponentialCyclesAreRejectedQuickly()
	{
		TemplateLibrary library = Library(("a", "{>b}{>b}"), ("b", "{>a}{>a}"));

		library.Validate().Select(error => error.Code).ShouldBe(["T024"]);

		TemplateLibrary library2 = Library(("bad", "{tagret} [ hello ]"));

		library2.Validate().Select(error => error.Code).ShouldBe(["T005", "T013"]);

		TemplateLibrary library3 = Library(("main", "[{>nothing}]"));

		library3.Validate().Select(error => error.Code).ShouldBe(["T023"]);
	}

	[Fact]
	public void Validate_UnusedSlotsAreNotReportedWhileTheLibraryHasErrors()
	{
		TemplateLibrary library = Library(("bad", "{tagret}"), ("ok", "{name}"));

		library.Validate().Select(error => error.Code).ShouldBe(["T005"]);

		TemplateLibrary library2 = Library(("plain", "hello"), ("main", "[{>plain}]"));

		library2.Validate().Select(error => error.Code).ShouldContain("T013");
	}

	[Fact]
	public void Names_ListsTemplatesInOrder()
	{
		TemplateLibrary library = Library(("b", "x"), ("a", "y"));

		library.Names.ShouldBe(["b", "a"]);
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
