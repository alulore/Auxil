using Auxil.Language;
using Auxil.Templates;
using ILanguage = Auxil.Language.ILanguage;

namespace Auxil.Tests.Templates;

/// <summary>Tests that every member the errors list as valid renders, never throws and is listed again by a wrong-kind error.</summary>
public sealed class TemplateGrammarConsistencyTests
{
	private static readonly string[] Slots = ["target", "item", "tag", "n", "tie", "noun"];

	private static readonly double[] Numbers =
	[
		-1e300,
		-9.5e18,
		-9e18,
		-1,
		-0.5,
		0,
		0.001,
		0.5,
		1,
		2,
		21,
		1_000_001,
		1e15,
		9e18,
		9.5e18,
		1e300,
	];

	private static readonly string[] Texts = ["", " ", "x", "old lantern", "Ünïcode ñ", "a-b c"];

	private static readonly (string Text, string Slot)[] WrongKindCases =
	[
		("{target.plural}", "target"),
		("{item.in_words}", "item"),
		("{n.with_article}", "n"),
		("{tie.in_words}", "tie"),
		("{item.topic}", "item"),
		("{target.as_object}", "target"),
	];

	private static readonly (string Text, string Slot)[] WrongLanguageCases =
	[
		("{item.with_article}", "item"),
		("{target.owner}", "target"),
		("{n.roughly}", "n"),
		("{target.has}", "target"),
		("{item.topic}", "item"),
	];

	public static TheoryData<string> LanguageCodes
	{
		get
		{
			TheoryData<string> rows = [];

			foreach (ILanguage language in Languages.All)
			{
				rows.Add(language.Code);
			}

			return rows;
		}
	}

	[Theory]
	[MemberData(nameof(LanguageCodes))]
	public void Render_EveryListedMemberRenders(string code) =>
		Unrenderable(code).ShouldBeEmpty("Listed members that fail to render");

	[Fact]
	public void Parse()
	{
		MissingFromFirstError("en", null, WrongKindCases)
			.ShouldBeEmpty("Wrong-kind errors that do not list every valid member");
		MissingFromFirstError("fr", Languages.French, WrongLanguageCases)
			.ShouldBeEmpty("Wrong-language errors that do not list every valid member");
	}

	[Fact]
	public void Render()
	{
		Cases.Each(
			(string code) =>
			{
				TemplateSchema schema = GrammarKit.Schema(Languages.Get(code));
				Template[] templates =
				[
					.. GrammarKit
						.Valid(schema, "n")
						.Select(usage => Template.Parse($"{{n.{usage}}}", schema)),
				];
				TemplateValues values = GrammarKit.Values(schema);

				Numbers
					.Select(number => values.Set("n", number))
					.SelectMany(_ => templates.Select(template => template.Render(values)))
					.ShouldAllBe(text => !text.Contains("NaN") && !text.Contains('{'));
			},
			["en", "fr", "de", "ru", "el", "ja", "ko", "zh"]
		);

		TemplateSchema schema2 = GrammarKit.Schema();
		Template template2 = Template.Parse("{item.plural(count)}", schema2);
		TemplateValues values2 = GrammarKit.Values(schema2);

		Numbers
			.Select(number => template2.Render(values2.Set("count", number)))
			.ShouldAllBe(text => text.StartsWith("old lantern", StringComparison.Ordinal));

		Cases.Each(
			(string code) =>
			{
				TemplateSchema schema = GrammarKit.Schema(Languages.Get(code));
				Template[] templates =
				[
					.. new[] { "item", "target", "tie" }.SelectMany(slot =>
						GrammarKit
							.Valid(schema, slot)
							.Select(usage => Template.Parse($"{{{slot}.{usage}}}", schema))
					),
				];
				TemplateValues values = GrammarKit.Values(schema);

				Texts
					.Select(text => GrammarKit.SetPerson(values.Set("item", text), "target", text))
					.SelectMany(_ => templates.Select(template => template.Render(values)))
					.ShouldAllBe(text => !text.Contains("NaN") && !text.Contains('{'));
			},
			["en", "fr", "ko", "ru"]
		);

		Cases.Each(
			(string code) =>
			{
				TemplateSchema schema = GrammarKit.Schema(Languages.Get(code));
				Template[] templates =
				[
					.. new[] { "noun", "target", "n", "count" }.SelectMany(slot =>
						GrammarKit
							.Valid(schema, slot)
							.Select(usage => Template.Parse($"{{{slot}.{usage}}}", schema))
					),
				];
				TemplateValues values = GrammarKit.Values(schema);
				Noun[] nouns =
				[
					new(""),
					new("x"),
					new("Ünï", Gender.Feminine),
					new("Wolf", Gender.Neuter, "Wölfe", "匹", true),
					new("loup", Gender.Masculine, ""),
				];

				nouns
					.SelectMany(noun =>
						Numbers.Select(number => values.Noun("noun", noun).Set("count", number))
					)
					.SelectMany(_ => templates.Select(template => template.Render(values)))
					.ShouldAllBe(text => !text.Contains("NaN") && !text.Contains('{'));
			},
			["en", "fr", "de", "ja", "zh"]
		);
	}

	[Fact]
	public void Check()
	{
		TemplateLibrary library = EveryMemberLibrary();

		library.Validate().Where(error => error.Severity == TemplateSeverity.Error).ShouldBeEmpty();
		TemplateCheck.Run(library).Where(issue => issue.Code == "C002").ShouldBeEmpty();

		TemplateGrammar
			.Members.Select(member =>
				member.Usages.All(usage => TemplateMembers.NameOf(usage) == member.Name)
			)
			.ShouldAllBe(named => named);
	}

	private static TemplateLibrary EveryMemberLibrary()
	{
		TemplateSchema schema = GrammarKit.Schema();
		TemplateLibrary library = new(schema);
		int index = 0;

		foreach (string slot in Slots)
		{
			foreach (string usage in GrammarKit.Valid(schema, slot))
			{
				library.Add($"t{index++}", $"{{{slot}.{usage}}}");
			}
		}

		return library;
	}

	private static List<string> Unrenderable(string code)
	{
		ILanguage language = Languages.Get(code);
		TemplateSchema schema = GrammarKit.Schema(language);
		TemplateValues values = GrammarKit.Values(schema);
		List<string> offenders = [];
		int checkedCount = 0;

		foreach (string slot in Slots)
		{
			foreach (string usage in GrammarKit.Valid(schema, slot))
			{
				checkedCount++;
				string text = $"{{{slot}.{usage}}}";

				try
				{
					string rendered = Template.Parse(text, schema).Render(values);

					if (rendered.Contains("NaN", StringComparison.Ordinal))
					{
						offenders.Add($"{code} {text} rendered \"{rendered}\"");
					}
				}
				catch (Exception exception)
				{
					offenders.Add(
						$"{code} {text} threw {exception.GetType().Name}: {exception.Message}"
					);
				}
			}
		}

		if (checkedCount == 0)
		{
			offenders.Add($"{code} lists no members at all");
		}

		return offenders;
	}

	private static List<string> MissingFromFirstError(
		string code,
		ILanguage? language,
		(string Text, string Slot)[] cases
	)
	{
		TemplateSchema schema = GrammarKit.Schema(Languages.Get(code));
		List<string> missing = [];

		foreach ((string text, string slot) in cases)
		{
			IReadOnlyList<TemplateError> errors = GrammarKit.Errors(text, language);

			if (errors.Count == 0)
			{
				missing.Add($"{text}: no error at all");
				continue;
			}

			string message = errors[0].Message;
			string[] unlisted =
			[
				.. GrammarKit
					.Valid(schema, slot)
					.Where(usage => !message.Contains(usage, StringComparison.Ordinal)),
			];

			if (unlisted.Length > 0)
			{
				missing.Add($"{text}: \"{message}\" lacks {string.Join(", ", unlisted)}");
			}
		}

		return missing;
	}
}
