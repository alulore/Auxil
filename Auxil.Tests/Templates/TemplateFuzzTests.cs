using Auxil.Randomness;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests that no text can make the parser or renderer throw.</summary>
public sealed class TemplateFuzzTests
{
	private const string ALPHABET = "{}[]|.()<>=!\"' abcif";

	private static readonly string[] Pieces =
	[
		"if",
		"else",
		"end",
		"and",
		"or",
		"not",
		"true",
		"false",
		"{if ",
		"{else}",
		"{else if ",
		"{end}",
		"{>",
		"{name}",
		"{target.obj}",
		"{tired}",
		"mood > 0.5",
		"tie == \"lover\"",
		".upper",
		".suffix(",
		"{{",
		"}}",
		"[[",
		"]]",
	];

	[Fact]
	public void TryParse_NeverThrowsOnRandomText()
	{
		FuzzResult result = Fuzz(20_000, new Seed(2026));

		result.ShouldBe(new FuzzResult(20_000, 0));
	}

	[Fact]
	public void TryParse_NeverThrowsOnRandomTextWithAnotherSeed()
	{
		FuzzResult result = Fuzz(20_000, new Seed(99));

		result.ShouldBe(new FuzzResult(20_000, 0));
	}

	[Fact]
	public void TryParse_SomeRandomTextIsValidSoTheRenderPathIsExercised() =>
		CountParsed(20_000, new Seed(5)).ShouldBeGreaterThan(100);

	[Fact]
	public void Library_NeverThrowsOnRandomTextAndCheckRunsOnWhatParsed()
	{
		TemplateLibrary library = new(TemplateKit.Schema());
		Dice dice = new(new Seed(8));

		AddRandom(library, dice, 1_500);
		library.Validate();

		IReadOnlyList<TemplateCheckIssue> issues = TemplateCheck.Run(
			library,
			new TemplateCheckOptions { MaxCombinations = 64 }
		);

		issues
			.Select(issue => issue.Code)
			.Except(["C001", "C002", "C003", "C004", "C005", "C006", "C007", "C008"])
			.ShouldBeEmpty();
	}

	private static FuzzResult Fuzz(int count, Seed seed)
	{
		Dice dice = new(seed);
		TemplateSchema schema = TemplateKit.Schema();
		TemplateValues values = TemplateKit.Values(schema);
		int attempts = 0;
		int inconsistent = 0;

		for (int i = 0; i < count; i++)
		{
			string text = RandomText(dice);
			bool ok = Template.TryParse(
				text,
				schema,
				out Template? template,
				out IReadOnlyList<TemplateError> errors
			);
			inconsistent += Consistency(ok, template, errors, values, dice);
			attempts++;
		}

		return new FuzzResult(attempts, inconsistent);
	}

	private static int CountParsed(int count, Seed seed)
	{
		Dice dice = new(seed);
		TemplateSchema schema = TemplateKit.Schema();
		int parsed = 0;

		for (int i = 0; i < count; i++)
		{
			parsed += Template.TryParse(RandomText(dice), schema, out _, out _) ? 1 : 0;
		}

		return parsed;
	}

	private static void AddRandom(TemplateLibrary library, Dice dice, int count)
	{
		for (int i = 0; i < count; i++)
		{
			library.Add($"t{i}", RandomText(dice));
		}
	}

	private static int Consistency(
		bool ok,
		Template? template,
		IReadOnlyList<TemplateError> errors,
		TemplateValues values,
		Dice dice
	)
	{
		bool hasError = errors.Any(error => error.Severity == TemplateSeverity.Error);

		if (ok != (template is not null) || ok == hasError)
		{
			return 1;
		}

		template?.Render(values, dice);

		return 0;
	}

	private static string RandomText(Dice dice)
	{
		int length = dice.Range(0, 24);
		System.Text.StringBuilder builder = new();

		for (int i = 0; i < length; i++)
		{
			builder.Append(
				dice.Chance(0.35)
					? Pieces[dice.Range(0, Pieces.Length)]
					: ALPHABET[dice.Range(0, ALPHABET.Length)]
			);
		}

		return builder.ToString();
	}

	private sealed record FuzzResult(int Attempts, int Inconsistent);
}
