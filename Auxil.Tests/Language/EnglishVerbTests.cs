using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Present-tense verb agreement.</summary>
public sealed class EnglishVerbTests
{
	private static readonly string[] Verbs =
	[
		"go",
		"be",
		"have",
		"do",
		"try",
		"play",
		"fix",
		"watch",
	];

	public static TheoryData<PronounSet, string, string> Agreement()
	{
		EnglishPronouns pronouns = Languages.English.Pronouns;
		TheoryData<PronounSet, string, string> data = [];
		AddRow(
			data,
			pronouns.He,
			["goes", "is", "has", "does", "tries", "plays", "fixes", "watches"]
		);
		AddRow(
			data,
			pronouns.She,
			["goes", "is", "has", "does", "tries", "plays", "fixes", "watches"]
		);
		AddRow(
			data,
			pronouns.It,
			["goes", "is", "has", "does", "tries", "plays", "fixes", "watches"]
		);
		AddRow(data, pronouns.I, ["go", "am", "have", "do", "try", "play", "fix", "watch"]);
		AddRow(data, pronouns.You, ["go", "are", "have", "do", "try", "play", "fix", "watch"]);
		AddRow(data, pronouns.We, ["go", "are", "have", "do", "try", "play", "fix", "watch"]);
		AddRow(data, pronouns.They, ["go", "are", "have", "do", "try", "play", "fix", "watch"]);
		return data;
	}

	private static void AddRow(
		TheoryData<PronounSet, string, string> data,
		PronounSet subject,
		string[] expected
	)
	{
		for (int i = 0; i < Verbs.Length; i++)
		{
			data.Add(subject, Verbs[i], expected[i]);
		}
	}

	[Theory]
	[MemberData(nameof(Agreement))]
	public void Verb_AgreesWithEveryPronoun(PronounSet subject, string verb, string expected) =>
		Languages.English.Verb(verb, subject).ShouldBe(expected);

	[Theory]
	[InlineData("can")]
	[InlineData("must")]
	[InlineData("will")]
	[InlineData("should")]
	[InlineData("may")]
	[InlineData("could")]
	[InlineData("would")]
	[InlineData("might")]
	[InlineData("shall")]
	[InlineData("ought")]
	public void Verb_ModalsNeverChange(string modal)
	{
		English english = Languages.English;
		english.Verb(modal, english.Pronouns.She).ShouldBe(modal);
		english.Verb(modal, english.Pronouns.They).ShouldBe(modal);
		english.Verb(modal, english.Pronouns.I).ShouldBe(modal);
	}

	[Theory]
	[InlineData("kiss", "kisses")]
	[InlineData("buzz", "buzzes")]
	[InlineData("push", "pushes")]
	[InlineData("carry", "carries")]
	[InlineData("obey", "obeys")]
	[InlineData("echo", "echoes")]
	[InlineData("veto", "vetoes")]
	[InlineData("undo", "undoes")]
	[InlineData("shampoo", "shampoos")]
	[InlineData("quiz", "quizzes")]
	[InlineData("run", "runs")]
	[InlineData("fly", "flies")]
	[InlineData("stay", "stays")]
	[InlineData("focus", "focuses")]
	public void Verb_ThirdPersonSpelling(string verb, string expected) =>
		Languages.English.Verb(verb, Languages.English.Pronouns.He).ShouldBe(expected);

	[Theory]
	[InlineData("Go", "Goes")]
	[InlineData("GO", "GOES")]
	[InlineData("Be", "Is")]
	[InlineData("BE", "IS")]
	[InlineData("Try", "Tries")]
	public void Verb_KeepsCapitalization(string verb, string expected) =>
		Languages.English.Verb(verb, Languages.English.Pronouns.She).ShouldBe(expected);

	[Theory]
	[InlineData("give up", "gives up")]
	[InlineData("look at", "looks at")]
	[InlineData("be careful", "is careful")]
	[InlineData("can see", "can see")]
	public void Verb_ChangesOnlyTheFirstWordOfAPhrasalVerb(string verb, string expected) =>
		Languages.English.Verb(verb, Languages.English.Pronouns.It).ShouldBe(expected);

	[Fact]
	public void Verb_CustomSingularTakesTheSForm() =>
		Languages
			.English.Verb(
				"go",
				Languages.English.Pronouns.Custom("xe", "xem", "xyr", "xyrs", "xemself")
			)
			.ShouldBe("goes");

	[Fact]
	public void Verb_CustomPluralTakesTheBaseForm() =>
		Languages
			.English.Verb(
				"be",
				Languages.English.Pronouns.Custom(
					"ze",
					"zir",
					"zir",
					"zirs",
					"zirself",
					plural: true
				)
			)
			.ShouldBe("are");

	[Theory]
	[InlineData("")]
	[InlineData("  ")]
	public void Verb_RejectsEmptyVerb(string verb) =>
		Should.Throw<ArgumentException>(() =>
			Languages.English.Verb(verb, Languages.English.Pronouns.He)
		);
}
