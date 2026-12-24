using Auxil.Language;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests person slots with PronounForms in other languages, Korean particles, one-of grammar and rough nouns.</summary>
public sealed class TemplateGrammarLanguageTests
{
	[Fact]
	public void Render()
	{
		Cases.Each(
			(string text, string expected) => GrammarKit.Render(text).ShouldBe(expected),
			[
				("{tie.with_article}", "a none"),
				("{tie.owner}", "none's"),
				("{tie.plural}", "nones"),
				("{tie.title_case}", "None"),
				("{tie.verb(\"look\")}", "looks"),
				("{tie.cap.with_article}", "a None"),
			]
		);

		Cases.Each(
			(double count, string expected) =>
				GrammarKit
					.Render("{count.roughly(\"wolf\")}", values => values.Set("count", count))
					.ShouldBe(expected),
			[
				(0, "no wolves"),
				(1, "one wolf"),
				(2, "a couple of wolves"),
				(3, "a few wolves"),
				(12, "about a dozen wolves"),
				(150, "hundreds of wolves"),
				(2.5, "2.5"),
				(-4, "-4"),
			]
		);

		GrammarKit.Render("{count.roughly}").ShouldBe("a few");
		GrammarKit.Render("{count.roughly(item)}").ShouldBe("a few old lanterns");
		GrammarKit
			.RenderTidy(
				"{target.subject} est partie avec {other.object}, et {other.subject} {other.reflexive} repose.",
				null,
				Languages.French
			)
			.ShouldBe("Elle est partie avec lui, et il se repose.");

		Cases.Each(
			(string code, string text, string expected) =>
				GrammarKit.Render(text, null, Languages.Get(code)).ShouldBe(expected),
			[
				("de", "{target.subject}/{target.reflexive}", "sie/sich"),
				("ru", "{other.subject}/{other.possessive_alone}", "он/его"),
				("el", "{target.subject}/{target.possessive}", "αυτή/της"),
				("zh", "{target.subject}/{target.reflexive}", "她/她自己"),
			]
		);

		TemplateSchema schema = GrammarKit.Schema(Languages.Korean);
		TemplateValues values2 = GrammarKit
			.Values(schema)
			.Person(
				"target",
				"마렌",
				new PronounForms("그것", "그것", "그것의", null, "그것 자체", Gender.Neuter, false)
			);

		Template.Parse("[{target.possessive_alone}]", schema).Render(values2).ShouldBeEmpty();

		Cases.Each(
			(string text, string expected) =>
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
					.ShouldBe(expected),
			[
				("{target.topic}", "마렌은"),
				("{target.as_subject}", "마렌이"),
				("{target.as_object}", "마렌을"),
				("{target.and}", "마렌과"),
				("{target.with}", "마렌과"),
				("{target.direction}", "마렌으로"),
				("{target.or}", "마렌이나"),
				("{target.and_informal}", "마렌이랑"),
				("{other.topic}", "조리는"),
				("{other.as_subject}", "조리가"),
				("{other.as_object}", "조리를"),
				("{other.and}", "조리와"),
				("{other.direction}", "조리로"),
				("{other.or}", "조리나"),
				("{item.direction}", "집으로"),
				("{tie.topic}", "none은(는)"),
				("{target.subject}{target.possessive}", "그녀그녀의"),
				("{target.topic.upper}", "마렌은"),
			]
		);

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
		GrammarKit
			.Render("{target.topic}{item.topic}", values => values.Clear(), Languages.Korean)
			.ShouldBeEmpty();
	}

	[Fact]
	public void Parse()
	{
		Cases.Each(
			(string text, string code) =>
			{
				TemplateError error = GrammarKit.Errors(text, Languages.Get(code))[0];

				error.Code.ShouldBe("T042");
				error.Message.ShouldContain("has no single fixed form in");
				error.Message.ShouldContain("Valid here: name, subject, object, ");
			},
			[
				("{target.possessive}", "fr"),
				("{target.possessive_alone}", "fr"),
				("{target.possessive}", "de"),
				("{target.possessive_alone}", "de"),
				("{target.possessive_alone}", "el"),
			]
		);

		Cases.Each(
			(string text, string code) =>
				GrammarKit.Errors(text, Languages.Get(code)).ShouldBeEmpty(),
			[
				("{target.possessive}", "ru"),
				("{target.possessive_alone}", "ru"),
				("{target.possessive}", "el"),
				("{target.possessive_alone}", "ko"),
			]
		);

		Cases.Each(
			(string text, string code, string message) =>
			{
				TemplateError error = GrammarKit.Errors(text, Languages.Get(code))[0];

				error.Code.ShouldBe("T041");
				error.Message.ShouldContain(message);
			},
			[
				(
					"{target.is}",
					"fr",
					"\"is\" is English-only, but this template's language is French (fr)."
				),
				("{target.has}", "ko", "\"has\" is English-only"),
				(
					"{item.topic}",
					"en",
					"\"topic\" is Korean-only, but this template's language is English (en)."
				),
				(
					"{target.as_object}",
					"fr",
					"\"as_object\" is Korean-only, but this template's language is French (fr)."
				),
				("{item.and_informal}", "de", "\"and_informal\" is Korean-only"),
			]
		);

		GrammarKit
			.Errors("{n.topic}", Languages.Korean)[0]
			.Message.ShouldContain("only works on text, one-of or person slots");
		GrammarKit
			.Errors("{target.iss}", Languages.French)[0]
			.Message.ShouldContain(
				"It is English-only, but this template's language is French (fr)."
			);
	}

	[Fact]
	public void Person()
	{
		Should
			.Throw<ArgumentException>(() =>
				new TemplateValues(GrammarKit.Schema(Languages.French)).Person(
					"target",
					"Maren",
					Languages.English.Pronouns.She
				)
			)
			.Message.ShouldContain("give it the PronounForms of that language");
		Should
			.Throw<ArgumentException>(() =>
				new TemplateValues(GrammarKit.Schema()).Person(
					"target",
					"Maren",
					Languages.French.Pronouns.She
				)
			)
			.Message.ShouldContain("give it a PronounSet");
	}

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
