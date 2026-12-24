using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Spelled-out numbers, checked against what the CLDR rule sets say.</summary>
public sealed class NumberInWordsTests
{
	[Fact]
	public void English()
	{
		Cases.Each(
			(long number, string expected) =>
				Languages.English.NumberInWords(number).ShouldBe(expected),
			[
				(0, "zero"),
				(1, "one"),
				(13, "thirteen"),
				(20, "twenty"),
				(21, "twenty-one"),
				(99, "ninety-nine"),
				(100, "one hundred"),
				(101, "one hundred one"),
				(200, "two hundred"),
				(1000, "one thousand"),
				(1234, "one thousand two hundred thirty-four"),
				(21000, "twenty-one thousand"),
				(1000000, "one million"),
				(2000000, "two million"),
				(-5, "minus five"),
			]
		);

		Cases.Each(
			(long number, string expected) =>
				Languages
					.English.NumberInWords(number, "spellout-numbering-year")
					.ShouldBe(expected),
			[(2, "two"), (1999, "nineteen ninety-nine")]
		);

		Languages
			.English.NumberInWords(1234567, "spellout-cardinal-verbose")
			.ShouldBe(
				"one million, two hundred and thirty-four thousand, five hundred and sixty-seven"
			);
	}

	[Fact]
	public void French()
	{
		Cases.Each(
			(long number, string expected) =>
				Languages.French.NumberInWords(number).ShouldBe(expected),
			[
				(21, "vingt-et-un"),
				(71, "soixante-et-onze"),
				(80, "quatre-vingts"),
				(81, "quatre-vingt-un"),
				(99, "quatre-vingt-dix-neuf"),
				(100, "cent"),
				(200, "deux cents"),
				(1000000, "un million"),
				(2000000, "deux millions"),
				(-5, "moins cinq"),
			]
		);

		Languages.French.NumberInWords(-5, "spellout-numbering").ShouldBe("moins cinq");

		Languages.French.NumberInWords(1000000).ShouldBe("un million");
		Languages.French.NumberInWords(3000000).ShouldBe("trois millions");
	}

	[Fact]
	public void German_HasNoSoftHyphens() =>
		Cases.Each(
			(long number, string expected) =>
				Languages.German.NumberInWords(number).ShouldBe(expected),
			[
				(0, "null"),
				(21, "einundzwanzig"),
				(100, "einhundert"),
				(1234, "eintausendzweihundertvierunddreißig"),
				(1000000, "eine Million"),
				(2000000, "zwei Millionen"),
			]
		);

	[Fact]
	public void Russian()
	{
		Cases.Each(
			(long number, string expected) =>
				Languages.Russian.NumberInWords(number).ShouldBe(expected),
			[
				(21, "двадцать один"),
				(1000, "одна тысяча"),
				(2024, "две тысячи двадцать четыре"),
				(2000000, "два миллиона"),
			]
		);

		Cases.Each(
			(long number, string expected) =>
				Languages
					.Russian.NumberInWords(number, "spellout-cardinal-feminine")
					.ShouldBe(expected),
			[(1, "одна"), (2, "две"), (21, "двадцать одна")]
		);
	}

	[Fact]
	public void Greek() =>
		Cases.Each(
			(long number, string expected) =>
				Languages.Greek.NumberInWords(number).ShouldBe(expected),
			[(21, "είκοσι ένα"), (200, "διακόσια"), (2000000, "δύο εκατομμύρια")]
		);

	[Fact]
	public void Japanese()
	{
		Cases.Each(
			(long number, string expected) =>
				Languages.Japanese.NumberInWords(number).ShouldBe(expected),
			[(21, "二十一"), (100, "百"), (1234, "千二百三十四"), (1000000, "百万")]
		);

		Languages.Japanese.NumberInWords(2024, "spellout-numbering-year").ShouldBe("二〇二四");
	}

	[Fact]
	public void Chinese() =>
		Cases.Each(
			(long number, string expected) =>
				Languages.Chinese.NumberInWords(number).ShouldBe(expected),
			[(21, "二十一"), (101, "一百〇一"), (1234, "一千二百三十四"), (-5, "负五")]
		);

	[Fact]
	public void Korean()
	{
		Cases.Each(
			(long number, string expected) =>
				Languages.Korean.NumberInWords(number).ShouldBe(expected),
			[(0, "공"), (21, "이십일"), (1234, "천이백삼십사")]
		);

		Languages.Korean.NumberInWords(21, "spellout-cardinal-native").ShouldBe("스물하나");
		Languages.Korean.NumberInWords(21, "spellout-cardinal-sinokorean").ShouldBe("이십일");
	}

	[Fact]
	public void LongMaxValue_FallsBackToGroupedDigits() =>
		Cases.Each(
			(string code, string expected) =>
				Languages.Get(code).NumberInWords(long.MaxValue).ShouldBe(expected),
			[
				("en", "9,223,372,036,854,775,807"),
				("de", "9.223.372.036.854.775.807"),
				("ru", "9 223 372 036 854 775 807"),
				("fr", "9 223 372 036 854 775 807"),
			]
		);

	[Fact]
	public void EveryRuleSet_SpellsExtremeNumbersWithoutFailing() =>
		Cases.Each(
			(string code) => RuleSetSweep.Failures(Languages.Get(code)).ShouldBeEmpty(),
			["en", "fr", "de", "ru", "el", "ja", "ko", "zh"]
		);

	[Fact]
	public void UnknownRuleSet_ThrowsNotSupported() =>
		Should
			.Throw<NotSupportedException>(() =>
				Languages.English.NumberInWords(1, "spellout-nonsense")
			)
			.Message.ShouldContain("spellout-nonsense");

	[Fact]
	public void PrivateRuleSet_IsNotAvailable() =>
		Should.Throw<NotSupportedException>(() => Languages.English.NumberInWords(1, "and"));

	[Fact]
	public void NumberRuleSets_ListsPublicSetsOnly()
	{
		Languages.English.NumberRuleSets.ShouldContain("spellout-cardinal");
		Languages.English.NumberRuleSets.ShouldContain("digits-ordinal");
		Languages.English.NumberRuleSets.ShouldNotContain("and");
		Languages.Russian.NumberRuleSets.ShouldContain("spellout-cardinal-feminine");
	}
}
