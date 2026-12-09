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

	public static TheoryData<string, string, string> ValidMembers
	{
		get
		{
			TheoryData<string, string, string> rows = [];

			foreach (ILanguage language in Languages.All)
			{
				TemplateSchema schema = GrammarKit.Schema(language);

				foreach (string slot in Slots)
				{
					foreach (string usage in GrammarKit.Valid(schema, slot))
					{
						rows.Add(language.Code, slot, usage);
					}
				}
			}

			return rows;
		}
	}

	public static TheoryData<string, string> WrongKindRows =>
		Listed(
			"en",
			("{target.plural}", "target"),
			("{item.in_words}", "item"),
			("{n.with_article}", "n"),
			("{tie.in_words}", "tie"),
			("{item.topic}", "item"),
			("{target.as_object}", "target")
		);

	public static TheoryData<string, string> FrenchRows =>
		Listed(
			"fr",
			("{item.with_article}", "item"),
			("{target.owner}", "target"),
			("{n.roughly}", "n"),
			("{target.has}", "target"),
			("{item.topic}", "item")
		);

	[Theory]
	[MemberData(nameof(ValidMembers))]
	public void Render_EveryListedMemberRenders(string code, string slot, string usage)
	{
		ILanguage language = Languages.Get(code);
		TemplateSchema schema = GrammarKit.Schema(language);
		Template template = Template.Parse($"{{{slot}.{usage}}}", schema);

		template.Render(GrammarKit.Values(schema)).ShouldNotContain("NaN");
	}

	[Theory]
	[MemberData(nameof(WrongKindRows))]
	public void Parse_WrongKindErrorListsEveryValidMember(string text, string usage) =>
		GrammarKit.Errors(text)[0].Message.ShouldContain(usage);

	[Theory]
	[MemberData(nameof(FrenchRows))]
	public void Parse_WrongLanguageErrorListsEveryValidMember(string text, string usage) =>
		GrammarKit.Errors(text, Languages.French)[0].Message.ShouldContain(usage);

	[Theory]
	[InlineData("en")]
	[InlineData("fr")]
	[InlineData("de")]
	[InlineData("ru")]
	[InlineData("el")]
	[InlineData("ja")]
	[InlineData("ko")]
	[InlineData("zh")]
	public void Render_NumberMembersNeverThrowOnAnyNumberInAnyLanguage(string code)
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
	}

	[Fact]
	public void Render_PluralWithACountNeverThrowsOnAnyCount()
	{
		TemplateSchema schema = GrammarKit.Schema();
		Template template = Template.Parse("{item.plural(count)}", schema);
		TemplateValues values = GrammarKit.Values(schema);

		Numbers
			.Select(number => template.Render(values.Set("count", number)))
			.ShouldAllBe(text => text.StartsWith("old lantern", StringComparison.Ordinal));
	}

	[Theory]
	[InlineData("en")]
	[InlineData("fr")]
	[InlineData("ko")]
	[InlineData("ru")]
	public void Render_TextAndPersonMembersNeverThrowOnAnyText(string code)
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
	}

	[Theory]
	[InlineData("en")]
	[InlineData("fr")]
	[InlineData("de")]
	[InlineData("ja")]
	[InlineData("zh")]
	public void Render_NounMembersNeverThrowOnAnyNounAndCount(string code)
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
	}

	[Fact]
	public void Check_ALibraryOfEveryMemberChecksWithoutThrowing()
	{
		TemplateLibrary library = EveryMemberLibrary();

		library.Validate().Where(error => error.Severity == TemplateSeverity.Error).ShouldBeEmpty();
		TemplateCheck.Run(library).Where(issue => issue.Code == "C002").ShouldBeEmpty();
	}

	[Fact]
	public void Check_EveryMemberHasAUsageThatNamesIt() =>
		TemplateGrammar
			.Members.Select(member =>
				member.Usages.All(usage => TemplateMembers.NameOf(usage) == member.Name)
			)
			.ShouldAllBe(named => named);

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

	private static TheoryData<string, string> Listed(
		string code,
		params (string Text, string Slot)[] cases
	)
	{
		TemplateSchema schema = GrammarKit.Schema(Languages.Get(code));
		TheoryData<string, string> rows = [];

		foreach ((string text, string slot) in cases)
		{
			foreach (string usage in GrammarKit.Valid(schema, slot))
			{
				rows.Add(text, usage);
			}
		}

		return rows;
	}
}
