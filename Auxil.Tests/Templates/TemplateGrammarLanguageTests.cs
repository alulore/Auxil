using Auxil.Language;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests person slots with PronounForms in other languages, Korean particles, one-of grammar and rough nouns.</summary>
public sealed class TemplateGrammarLanguageTests
{
	[Theory]
	[InlineData("{tie.with_article}", "a none")]
	[InlineData("{tie.owner}", "none's")]
	[InlineData("{tie.plural}", "nones")]
	[InlineData("{tie.title_case}", "None")]
	[InlineData("{tie.verb(\"look\")}", "looks")]
	[InlineData("{tie.cap.with_article}", "a None")]
	public void Render_OneOfSlotsGetTextGrammar(string text, string expected) =>
		GrammarKit.Render(text).ShouldBe(expected);

	[Theory]
	[InlineData(0, "no wolves")]
	[InlineData(1, "one wolf")]
	[InlineData(2, "a couple of wolves")]
	[InlineData(3, "a few wolves")]
	[InlineData(12, "about a dozen wolves")]
	[InlineData(150, "hundreds of wolves")]
	[InlineData(2.5, "2.5")]
	[InlineData(-4, "-4")]
	public void Render_RoughlyWithANoun(double count, string expected) =>
		GrammarKit
			.Render("{count.roughly(\"wolf\")}", values => values.Set("count", count))
			.ShouldBe(expected);

	[Fact]
	public void Render_RoughlyWithoutANounStaysTheBareWord() =>
		GrammarKit.Render("{count.roughly}").ShouldBe("a few");

	[Fact]
	public void Render_RoughlyTakesTheNounFromATextSlot() =>
		GrammarKit.Render("{count.roughly(item)}").ShouldBe("a few old lanterns");

	[Fact]
	public void Render_FrenchPersonUsesFrenchForms() =>
		GrammarKit
			.RenderTidy(
				"{target.subject} est partie avec {other.object}, et {other.subject} {other.reflexive} repose.",
				null,
				Languages.French
			)
			.ShouldBe("Elle est partie avec lui, et il se repose.");

	[Theory]
	[InlineData("de", "{target.subject}/{target.reflexive}", "sie/sich")]
	[InlineData("ru", "{other.subject}/{other.possessive_alone}", "он/его")]
	[InlineData("el", "{target.subject}/{target.possessive}", "αυτή/της")]
	[InlineData("zh", "{target.subject}/{target.reflexive}", "她/她自己")]
	public void Render_PersonFormsInEveryLanguage(string code, string text, string expected) =>
		GrammarKit.Render(text, null, Languages.Get(code)).ShouldBe(expected);

	[Fact]
	public void Render_ANullFormOfOneSetOnlyIsEmpty()
	{
		TemplateSchema schema = GrammarKit.Schema(Languages.Korean);
		TemplateValues values = GrammarKit
			.Values(schema)
			.Person(
				"target",
				"마렌",
				new PronounForms("그것", "그것", "그것의", null, "그것 자체", Gender.Neuter, false)
			);

		Template.Parse("[{target.possessive_alone}]", schema).Render(values).ShouldBeEmpty();
	}

	[Theory]
	[InlineData("{target.possessive}", "fr")]
	[InlineData("{target.possessive_alone}", "fr")]
	[InlineData("{target.possessive}", "de")]
	[InlineData("{target.possessive_alone}", "de")]
	[InlineData("{target.possessive_alone}", "el")]
	public void Parse_AFormTheLanguageNeverHasAsOneWordIsT042(string text, string code)
	{
		TemplateError error = GrammarKit.Errors(text, Languages.Get(code))[0];

		error.Code.ShouldBe("T042");
		error.Message.ShouldContain("has no single fixed form in");
		error.Message.ShouldContain("Valid here: name, subject, object, ");
	}

	[Theory]
	[InlineData("{target.possessive}", "ru")]
	[InlineData("{target.possessive_alone}", "ru")]
	[InlineData("{target.possessive}", "el")]
	[InlineData("{target.possessive_alone}", "ko")]
	public void Parse_AFormSomeSetHasIsAllowed(string text, string code) =>
		GrammarKit.Errors(text, Languages.Get(code)).ShouldBeEmpty();

	[Theory]
	[InlineData(
		"{target.is}",
		"fr",
		"\"is\" is English-only, but this template's language is French (fr)."
	)]
	[InlineData("{target.has}", "ko", "\"has\" is English-only")]
	[InlineData(
		"{item.topic}",
		"en",
		"\"topic\" is Korean-only, but this template's language is English (en)."
	)]
	[InlineData(
		"{target.as_object}",
		"fr",
		"\"as_object\" is Korean-only, but this template's language is French (fr)."
	)]
	[InlineData("{item.and_informal}", "de", "\"and_informal\" is Korean-only")]
	public void Parse_LanguageOnlyMembersAreT041(string text, string code, string message)
	{
		TemplateError error = GrammarKit.Errors(text, Languages.Get(code))[0];

		error.Code.ShouldBe("T041");
		error.Message.ShouldContain(message);
	}

	[Fact]
	public void Parse_ParticleOnANumberIsWrongKind() =>
		GrammarKit
			.Errors("{n.topic}", Languages.Korean)[0]
			.Message.ShouldContain("only works on text, one-of or person slots");

	[Fact]
	public void Parse_TypoOfAPersonMemberInAnotherLanguageBlamesTheLanguage() =>
		GrammarKit
			.Errors("{target.iss}", Languages.French)[0]
			.Message.ShouldContain(
				"It is English-only, but this template's language is French (fr)."
			);

	[Theory]
	[InlineData("{target.topic}", "마렌은")]
	[InlineData("{target.as_subject}", "마렌이")]
	[InlineData("{target.as_object}", "마렌을")]
	[InlineData("{target.and}", "마렌과")]
	[InlineData("{target.with}", "마렌과")]
	[InlineData("{target.direction}", "마렌으로")]
	[InlineData("{target.or}", "마렌이나")]
	[InlineData("{target.and_informal}", "마렌이랑")]
	[InlineData("{other.topic}", "조리는")]
	[InlineData("{other.as_subject}", "조리가")]
	[InlineData("{other.as_object}", "조리를")]
	[InlineData("{other.and}", "조리와")]
	[InlineData("{other.direction}", "조리로")]
	[InlineData("{other.or}", "조리나")]
	[InlineData("{item.direction}", "집으로")]
	[InlineData("{tie.topic}", "none은(는)")]
	[InlineData("{target.subject}{target.possessive}", "그녀그녀의")]
	[InlineData("{target.topic.upper}", "마렌은")]
	public void Render_KoreanParticles(string text, string expected) =>
		GrammarKit
			.Render(
				text,
				values =>
					values
						.Person("target", "마렌", Languages.Korean.Pronouns.She)
						.Person("other", "조리", Languages.Korean.Pronouns.He)
						.Set("item", "집"),
				Languages.Korean
			)
			.ShouldBe(expected);

	[Fact]
	public void Render_KoreanLine() =>
		GrammarKit
			.Render(
				"{target.topic} {other.and} {item.direction} 갔다.",
				values =>
					values
						.Person("target", "마렌", Languages.Korean.Pronouns.She)
						.Person("other", "조리", Languages.Korean.Pronouns.He)
						.Set("item", "집"),
				Languages.Korean
			)
			.ShouldBe("마렌은 조리와 집으로 갔다.");

	[Fact]
	public void Render_AnUnsetOrEmptyParticleSlotIsEmpty() =>
		GrammarKit
			.Render("{target.topic}{item.topic}", values => values.Clear(), Languages.Korean)
			.ShouldBeEmpty();

	[Fact]
	public void Person_PronounSetInANonEnglishSchemaIsRejected() =>
		Should
			.Throw<ArgumentException>(() =>
				new TemplateValues(GrammarKit.Schema(Languages.French)).Person(
					"target",
					"Maren",
					Languages.English.Pronouns.She
				)
			)
			.Message.ShouldContain("give it the PronounForms of that language");

	[Fact]
	public void Person_PronounFormsInAnEnglishSchemaIsRejected() =>
		Should
			.Throw<ArgumentException>(() =>
				new TemplateValues(GrammarKit.Schema()).Person(
					"target",
					"Maren",
					Languages.French.Pronouns.She
				)
			)
			.Message.ShouldContain("give it a PronounSet");

	[Fact]
	public void Check_SamplesPronounFormsInAnotherLanguage()
	{
		TemplateSchema schema = new TemplateSchema(Languages.French).Person("hero");
		TemplateLibrary library = new(schema);
		library.Add("t", "{hero.subject} {hero.subject} dort.");

		TemplateCheck
			.Run(library, new TemplateCheckOptions { SampleText = "Sam" })
			.Select(issue => issue.Input)
			.ShouldBe(["hero=\"Sam\" (elle)", "hero=\"Sam\" (il)", "hero=\"Sam\" (ils)"]);
	}
}
