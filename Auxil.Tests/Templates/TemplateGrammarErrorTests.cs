using Auxil.Language;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests that grammar members used on the wrong slot kind, language or arguments are parse errors.</summary>
public sealed class TemplateGrammarErrorTests
{
	[Theory]
	[InlineData(
		"{target.plural}",
		"T040",
		"{target} is a person slot, but \"plural\" only works on text, one-of or noun slots."
	)]
	[InlineData(
		"{item.subject}",
		"T040",
		"{item} is a text slot, but \"subject\" only works on person slots."
	)]
	[InlineData("{item.name}", "T040", "but \"name\" only works on person slots.")]
	[InlineData(
		"{item.in_words}",
		"T040",
		"{item} is a text slot, but \"in_words\" only works on number slots."
	)]
	[InlineData(
		"{n.with_article}",
		"T040",
		"{n} is a number slot, but \"with_article\" only works on text, one-of or noun slots."
	)]
	[InlineData(
		"{tie.in_words}",
		"T040",
		"{tie} is a one-of slot, but \"in_words\" only works on number slots."
	)]
	[InlineData("{n.owner}", "T040", "\"owner\" only works on text, one-of or person slots.")]
	[InlineData(
		"{target.subject.object}",
		"T040",
		"after a property or transform the value is text, but \"object\" only works on person slots."
	)]
	[InlineData(
		"{count.in_words.in_words}",
		"T040",
		"after a property or transform the value is text, but \"in_words\" only works on number slots."
	)]
	[InlineData(
		"{target.subject.verb(\"go\").roughly}",
		"T040",
		"\"roughly\" only works on number slots."
	)]
	public void Parse_WrongSlotKindNamesTheKindAndListsTheValidOnes(
		string text,
		string code,
		string message
	)
	{
		TemplateError error = GrammarKit.Errors(text)[0];

		error.Code.ShouldBe(code);
		error.Message.ShouldContain(message);
		error.Message.ShouldContain("Valid here: ");
	}

	[Theory]
	[InlineData("{target.subjet}", "Did you mean \"subject\"?")]
	[InlineData("{target.reflexiv}", "Did you mean \"reflexive\"?")]
	[InlineData("{item.with_artcle}", "Did you mean \"with_article\"?")]
	[InlineData("{item.titlecase}", "Did you mean \"title_case\"?")]
	[InlineData("{n.in_word}", "Did you mean \"in_words\"?")]
	[InlineData("{n.ordinal_in_word}", "Did you mean \"ordinal_in_words\"?")]
	[InlineData("{count.count_in_wrds(\"x\")}", "Did you mean \"count_in_words\"?")]
	[InlineData("{tag.ob}", "Did you mean \"obj\"?")]
	public void Parse_UnknownMemberSuggestsTheClosestValidOne(string text, string suggestion)
	{
		TemplateError error = GrammarKit.Errors(text)[0];

		error.Code.ShouldBe("T006");
		error.Message.ShouldContain(suggestion);
	}

	[Fact]
	public void Parse_TypoOfAMemberOfAnotherKindSuggestsItAndSaysItDoesNotWorkHere()
	{
		TemplateError error = GrammarKit.Errors("{item.subjet}")[0];

		error.Code.ShouldBe("T006");
		error.Message.ShouldContain(
			"Did you mean \"subject\"? It does not work here: {item} is a text slot. Valid here: "
		);
	}

	[Fact]
	public void Parse_TypoOfAnEnglishOnlyMemberInFrenchBlamesTheLanguage()
	{
		TemplateError error = GrammarKit.Errors("{item.with_artcle}", Languages.French)[0];

		error.Code.ShouldBe("T006");
		error.Message.ShouldContain(
			"Did you mean \"with_article\"? It is English-only, but this template's language is French (fr). Valid here: "
		);
	}

	[Fact]
	public void Parse_UnknownMemberWithNoCloseNameHasNoSuggestion()
	{
		TemplateError error = GrammarKit.Errors("{target.qqqqqq}")[0];

		error.Code.ShouldBe("T006");
		error.Message.ShouldContain("\"qqqqqq\"");
		error.Message.ShouldNotContain("Did you mean");
	}

	[Theory]
	[InlineData("{item.with_article}", "fr", "French (fr)")]
	[InlineData("{item.plural}", "de", "German (de)")]
	[InlineData("{target.owner}", "ru", "Russian (ru)")]
	[InlineData("{target.verb(\"go\")}", "fr", "French (fr)")]
	[InlineData("{count.roughly}", "ja", "Japanese (ja)")]
	[InlineData("{count.time_ago}", "el", "Greek (el)")]
	public void Parse_EnglishOnlyMembersAreRejectedInOtherLanguages(
		string text,
		string code,
		string language
	)
	{
		TemplateError error = GrammarKit.Errors(text, Languages.Get(code))[0];

		error.Code.ShouldBe("T041");
		error.Message.ShouldContain(
			$"is English-only, but this template's language is {language}."
		);
		error.Message.ShouldContain("Valid here: ");
	}

	[Theory]
	[InlineData("fr", "{n.in_words} {n.ordinal} {n.ordinal_in_words} {target.subject}")]
	[InlineData("ru", "{n.in_words} {n.ordinal} {n.ordinal_in_words} {target.reflexive}")]
	[InlineData("ja", "{n.in_words.cap} {n.ordinal}")]
	public void Parse_LanguageNeutralMembersWorkInEveryLanguage(string code, string text) =>
		GrammarKit.Errors(text, Languages.Get(code)).ShouldBeEmpty();

	[Theory]
	[InlineData(
		"{wolf.plural(item)}",
		"plural: the count must be a number slot or a whole number, but item is text"
	)]
	[InlineData("{wolf.plural(tie)}", "but tie is one of: none, lover")]
	[InlineData("{wolf.plural(2.5)}", "the count must be a number slot or a whole number, not 2.5")]
	[InlineData(
		"{wolf.plural(\"3\")}",
		"the count must be a number slot or a whole number, not \"3\""
	)]
	[InlineData(
		"{count.verb(3)}",
		"verb: the word must be a quoted word such as \"look\" or a text slot, not 3"
	)]
	[InlineData("{count.verb(\"\")}", "verb: the word must be a quoted word")]
	[InlineData("{count.verb(\" \")}", "verb: the word must be a quoted word")]
	[InlineData("{count.verb(n)}", "but n is a number")]
	[InlineData("{count.count(2)}", "count: the noun must be a noun slot")]
	public void Parse_BadGrammarArgumentIsT009(string text, string message)
	{
		TemplateError error = GrammarKit.Errors(text)[0];

		error.Code.ShouldBe("T009");
		error.Message.ShouldContain(message);
	}

	[Theory]
	[InlineData("{target.verb}", "transform verb takes 1 argument but got 0")]
	[InlineData("{item.verb}", "transform verb takes 1 argument but got 0")]
	[InlineData("{count.count}", "transform count takes 1 argument but got 0")]
	[InlineData("{wolf.plural(count, count)}", "transform plural takes 0 or 1 arguments but got 2")]
	[InlineData("{item.with_article(1)}", "transform with_article takes 0 arguments but got 1")]
	[InlineData("{target.verb(\"a\", \"b\")}", "transform verb takes 1 argument but got 2")]
	public void Parse_WrongNumberOfGrammarArgumentsIsT008(string text, string message)
	{
		TemplateError error = GrammarKit.Errors(text)[0];

		error.Code.ShouldBe("T008");
		error.Message.ShouldContain(message);
	}

	[Theory]
	[InlineData("{target.subject(1)}")]
	[InlineData("{target.name(\"x\")}")]
	public void Parse_PersonMembersTakeNoArguments(string text) =>
		GrammarKit.Errors(text)[0].Message.ShouldContain("is a property and takes no arguments");

	[Fact]
	public void Parse_PersonInAConditionIsAnError()
	{
		TemplateError error = GrammarKit.Errors("{if target == \"x\"}a{end}")[0];

		error.Code.ShouldBe("T020");
		error.Message.ShouldContain("target is a person");
		error.Message.ShouldContain("use a flag or a one-of slot");
	}

	[Fact]
	public void Parse_ABareLoneSlotOfAPersonInAConditionIsAnError() =>
		GrammarKit.Errors("{if target}a{end}")[0].Code.ShouldBe("T020");

	[Fact]
	public void Parse_ReportsEveryGrammarErrorInOneTemplate() =>
		GrammarKit
			.Errors("{target.plural} {item.subject} {n.with_article}")
			.Select(error => error.Code)
			.ShouldBe(["T040", "T040", "T040"]);

	[Theory]
	[InlineData("plural")]
	[InlineData("owner")]
	[InlineData("in_words")]
	[InlineData("verb")]
	public void Schema_AGrammarNameCannotBeDeclaredAsATransform(string name) =>
		Should
			.Throw<ArgumentException>(() =>
				new TemplateSchema().Transform(name, (value, _) => value)
			)
			.Message.ShouldContain("is a built-in grammar transform");

	[Theory]
	[InlineData("plural")]
	[InlineData("count")]
	[InlineData("title_case")]
	public void Schema_AGrammarNameCannotBeAPropertyName(string name) =>
		Should
			.Throw<ArgumentException>(() => new TemplateSchema().Text("x", name))
			.Message.ShouldContain("is also a transform");

	[Fact]
	public void Schema_PersonMemberNamesStayFreeForTextProperties()
	{
		TemplateSchema schema = new TemplateSchema(Languages.English)
			.Text("x", "subject", "name")
			.WithTidy(TemplateTidy.None);
		TemplateValues values = new TemplateValues(schema)
			.Set("x", "a")
			.SetProperty("x", "subject", "S")
			.SetProperty("x", "name", "N");

		Template.Parse("{x.subject}{x.name}", schema).Render(values).ShouldBe("SN");
	}
}
