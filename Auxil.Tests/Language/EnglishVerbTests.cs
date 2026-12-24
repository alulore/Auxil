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

	[Fact]
	public void Verb()
	{
		Cases.Each(
			(PronounSet subject, string verb, string expected) =>
				Languages.English.Verb(verb, subject).ShouldBe(expected),
			[.. Agreement().Select(row => row.Data)]
		);

		Cases.Each(
			(string modal) =>
			{
				English english = Languages.English;
				english.Verb(modal, english.Pronouns.She).ShouldBe(modal);
				english.Verb(modal, english.Pronouns.They).ShouldBe(modal);
				english.Verb(modal, english.Pronouns.I).ShouldBe(modal);
			},
			["can", "must", "will", "should", "may", "could", "would", "might", "shall", "ought"]
		);

		Cases.Each(
			(string verb, string expected) =>
				Languages.English.Verb(verb, Languages.English.Pronouns.He).ShouldBe(expected),
			[
				("kiss", "kisses"),
				("buzz", "buzzes"),
				("push", "pushes"),
				("carry", "carries"),
				("obey", "obeys"),
				("echo", "echoes"),
				("veto", "vetoes"),
				("undo", "undoes"),
				("shampoo", "shampoos"),
				("quiz", "quizzes"),
				("run", "runs"),
				("fly", "flies"),
				("stay", "stays"),
				("focus", "focuses"),
			]
		);

		Cases.Each(
			(string verb, string expected) =>
				Languages.English.Verb(verb, Languages.English.Pronouns.She).ShouldBe(expected),
			[("Go", "Goes"), ("GO", "GOES"), ("Be", "Is"), ("BE", "IS"), ("Try", "Tries")]
		);

		Cases.Each(
			(string verb, string expected) =>
				Languages.English.Verb(verb, Languages.English.Pronouns.It).ShouldBe(expected),
			[
				("give up", "gives up"),
				("look at", "looks at"),
				("be careful", "is careful"),
				("can see", "can see"),
			]
		);

		Languages
			.English.Verb(
				"go",
				Languages.English.Pronouns.Custom("xe", "xem", "xyr", "xyrs", "xemself")
			)
			.ShouldBe("goes");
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

		Cases.Each(
			(string verb) =>
				Should.Throw<ArgumentException>(() =>
					Languages.English.Verb(verb, Languages.English.Pronouns.He)
				),
			["", "  "]
		);
	}
}
