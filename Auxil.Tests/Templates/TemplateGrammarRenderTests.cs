using Auxil.Language;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests that the grammar members of person, text and number slots render as the language says.</summary>
public sealed class TemplateGrammarRenderTests
{
	public static TheoryData<PronounSet, string> Pronouns =>
		new()
		{
			{ Languages.English.Pronouns.She, "She looks tired." },
			{ Languages.English.Pronouns.He, "He looks tired." },
			{ Languages.English.Pronouns.They, "They look tired." },
			{ Languages.English.Pronouns.You, "You look tired." },
			{ Languages.English.Pronouns.I, "I look tired." },
		};

	[Theory]
	[InlineData("{target}", "Maren")]
	[InlineData("{target.name}", "Maren")]
	[InlineData("{target.subject}", "she")]
	[InlineData("{target.object}", "her")]
	[InlineData("{target.possessive}", "her")]
	[InlineData("{target.possessive_alone}", "hers")]
	[InlineData("{target.reflexive}", "herself")]
	[InlineData("{target.is}", "is")]
	[InlineData("{target.was}", "was")]
	[InlineData("{target.has}", "has")]
	[InlineData("{other.possessive_alone}", "his")]
	[InlineData("{target.owner}", "Maren's")]
	[InlineData("{target.verb(\"look\")}", "looks")]
	[InlineData("{other.verb(\"try\")}", "tries")]
	[InlineData("{target.owner} cat and {other.owner} dog", "Maren's cat and Jory's dog")]
	[InlineData("{target.subject.cap}", "She")]
	[InlineData("{target.owner.upper}", "MAREN'S")]
	[InlineData("{target.name.with_article}", "a Maren")]
	[InlineData("{target.name.plural}", "Marens")]
	public void Render_PersonMembers(string text, string expected) =>
		GrammarKit.Render(text).ShouldBe(expected);

	[Theory]
	[InlineData("{item.with_article}", "an old lantern")]
	[InlineData("{wolf.with_article}", "a wolf")]
	[InlineData("{item.plural}", "old lanterns")]
	[InlineData("{wolf.plural}", "wolves")]
	[InlineData("{wolf.plural(count)}", "wolves")]
	[InlineData("{wolf.plural(1)}", "wolf")]
	[InlineData("{wolf.plural(0)}", "wolves")]
	[InlineData("{item.plural(2)}", "old lanterns")]
	[InlineData("{wolf.owner}", "wolf's")]
	[InlineData("{item.title_case}", "Old Lantern")]
	[InlineData("{wolf.verb(\"howl\")}", "howls")]
	[InlineData("{tag.obj.with_article}", "a tagged")]
	[InlineData("{item.with_article.cap}", "An old lantern")]
	public void Render_TextTransforms(string text, string expected) =>
		GrammarKit.Render(text).ShouldBe(expected);

	[Theory]
	[InlineData("{count.in_words}", "three")]
	[InlineData("{n.in_words}", "twenty-one")]
	[InlineData("{n.ordinal}", "21st")]
	[InlineData("{n.ordinal_in_words}", "twenty-first")]
	[InlineData("{count.roughly}", "a few")]
	[InlineData("{count.count(\"wolf\")}", "3 wolves")]
	[InlineData("{count.count_in_words(\"wolf\")}", "three wolves")]
	[InlineData("{n.count_in_words(item)}", "twenty-one old lanterns")]
	[InlineData("{count.time_ago}", "three days ago")]
	[InlineData("{count.time_from_now}", "in three days")]
	[InlineData("{count.verb(\"look\")}", "look")]
	[InlineData("{count.in_words.cap}", "Three")]
	[InlineData("{count.in_words.with_article}", "a three")]
	public void Render_NumberTransforms(string text, string expected) =>
		GrammarKit.Render(text).ShouldBe(expected);

	[Fact]
	public void Render_GivesAnArticleAndObjectPronounWithSentenceCapital() =>
		GrammarKit
			.RenderTidy("{target.subject} gave {item.with_article} to {other.object}.")
			.ShouldBe("She gave an old lantern to him.");

	[Fact]
	public void Render_TwoPossessivesInOneLineSurviveTidy() =>
		GrammarKit
			.RenderTidy("{target.owner} lantern and {other.owner} \"{other.owner}\" cat.")
			.ShouldBe("Maren's lantern and Jory's \"Jory's\" cat.");

	[Theory]
	[InlineData(3, "3 wolves howled.")]
	[InlineData(1, "1 wolf howled.")]
	[InlineData(0, "0 wolves howled.")]
	[InlineData(2.5, "2.5 wolves howled.")]
	public void Render_PluralFollowsTheCount(double count, string expected) =>
		GrammarKit
			.RenderTidy("{count} {wolf.plural(count)} howled.", values =>
				values.Set("count", count)
			)
			.ShouldBe(expected);

	[Theory]
	[MemberData(nameof(Pronouns))]
	public void Render_VerbAgreesWithThePronoun(PronounSet pronouns, string expected) =>
		GrammarKit
			.RenderTidy("{target.subject} {target.verb(\"look\")} tired.", values =>
				values.Person("target", "Maren", pronouns)
			)
			.ShouldBe(expected);

	[Theory]
	[InlineData("Maren", "Maren's lantern")]
	[InlineData("James", "James's lantern")]
	[InlineData("NASA", "NASA's lantern")]
	public void Render_OwnerIsThePossessiveOfTheName(string name, string expected) =>
		GrammarKit
			.Render("{target.owner} lantern", values =>
				values.Person("target", name, Languages.English.Pronouns.She)
			)
			.ShouldBe(expected);

	[Theory]
	[InlineData(0, "no wolves")]
	[InlineData(1, "one wolf")]
	[InlineData(21, "twenty-one wolves")]
	[InlineData(1000, "one thousand wolves")]
	public void Render_CountInWords(double count, string expected) =>
		GrammarKit
			.Render("{count.count_in_words(\"wolf\")}", values => values.Set("count", count))
			.ShouldBe(expected);

	[Theory]
	[InlineData(0, "none")]
	[InlineData(2, "a couple")]
	[InlineData(7, "several")]
	[InlineData(1500, "thousands")]
	public void Render_Roughly(double count, string expected) =>
		GrammarKit
			.Render("{count.roughly}", values => values.Set("count", count))
			.ShouldBe(expected);

	[Theory]
	[InlineData(1, "looks")]
	[InlineData(2, "look")]
	[InlineData(0, "look")]
	public void Render_NumberVerbIsSingularOnlyForOne(double count, string expected) =>
		GrammarKit
			.Render("{count.verb(\"look\")}", values => values.Set("count", count))
			.ShouldBe(expected);

	[Theory]
	[InlineData(0.5, "12 hours ago", "in 12 hours")]
	[InlineData(1, "yesterday", "tomorrow")]
	[InlineData(-2, "in two days", "two days ago")]
	[InlineData(0, "just now", "in a moment")]
	public void Render_TimeUsesDays(double days, string ago, string fromNow)
	{
		string text = "{count.time_ago}|{count.time_from_now}";

		GrammarKit.Render(text, values => values.Set("count", days)).ShouldBe($"{ago}|{fromNow}");
	}

	[Theory]
	[InlineData("fr", "{n.ordinal}", "21e")]
	[InlineData("de", "{n.in_words}", "einundzwanzig")]
	[InlineData("de", "{n.ordinal}", "21.")]
	[InlineData("fr", "{n.in_words}", "vingt-et-un")]
	[InlineData("ru", "{n.ordinal}", "21-й")]
	[InlineData(
		"fr",
		"{target}, {target.subject}, {target.object}, {target.reflexive}",
		"Maren, elle, elle, se"
	)]
	[InlineData("ru", "{target.subject} {target.possessive} {target.reflexive}", "она её себя")]
	[InlineData("ja", "{target.subject}{target.possessive}", "彼女彼女の")]
	public void Render_OtherLanguages(string code, string text, string expected) =>
		GrammarKit.Render(text, null, Languages.Get(code)).ShouldBe(expected);

	[Theory]
	[InlineData("{n.in_words}", 2.5, "2.5")]
	[InlineData("{n.ordinal}", 0.1, "0.1")]
	[InlineData("{n.roughly}", -3, "-3")]
	[InlineData("{n.in_words}", -3, "minus three")]
	[InlineData("{n.count(\"wolf\")}", 1.5, "1.5 wolves")]
	[InlineData("{n.time_ago}", 1e300, "29,247 years ago")]
	public void Render_NumbersThatAreNotWholeStayDigits(
		string text,
		double value,
		string expected
	) => GrammarKit.Render(text, values => values.Set("n", value)).ShouldBe(expected);

	[Theory]
	[InlineData("{n.in_words}")]
	[InlineData("{n.ordinal}")]
	[InlineData("{n.count(\"wolf\")}")]
	[InlineData("{n.time_ago}")]
	[InlineData("{n.verb(\"look\")}")]
	public void Render_AnUnsetNumberIsEmpty(string text) =>
		GrammarKit.Render(text, values => values.Clear()).ShouldBeEmpty();

	[Theory]
	[InlineData("{target.subject}")]
	[InlineData("{target.owner}")]
	[InlineData("{target.verb(\"look\")}")]
	[InlineData("{item.with_article}")]
	[InlineData("{item.plural(count)}")]
	[InlineData("{item.verb(\"look\")}")]
	public void Render_AnUnsetSlotIsEmpty(string text) =>
		GrammarKit.Render(text, values => values.Clear().Set("count", 2)).ShouldBeEmpty();

	[Fact]
	public void Render_OptionalAroundAPersonShowsOnlyWhenThePersonIsSet()
	{
		TemplateSchema schema = GrammarKit.Schema();
		Template template = Template.Parse("Hi[ {target}, {target.subject} waves]!", schema);
		TemplateValues values = GrammarKit.Values(schema);
		string shown = template.Render(values);

		template.Render(values.Clear()).ShouldBe("Hi!");
		shown.ShouldBe("Hi Maren, she waves!");
	}
}
