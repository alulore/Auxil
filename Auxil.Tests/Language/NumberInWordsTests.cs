using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Spelled-out numbers, checked against what the CLDR rule sets say.</summary>
public sealed class NumberInWordsTests
{
	[Theory]
	[InlineData(0, "zero")]
	[InlineData(1, "one")]
	[InlineData(13, "thirteen")]
	[InlineData(20, "twenty")]
	[InlineData(21, "twenty-one")]
	[InlineData(99, "ninety-nine")]
	[InlineData(100, "one hundred")]
	[InlineData(101, "one hundred one")]
	[InlineData(200, "two hundred")]
	[InlineData(1000, "one thousand")]
	[InlineData(1234, "one thousand two hundred thirty-four")]
	[InlineData(21000, "twenty-one thousand")]
	[InlineData(1000000, "one million")]
	[InlineData(2000000, "two million")]
	[InlineData(-5, "minus five")]
	public void English(long number, string expected) =>
		Languages.English.NumberInWords(number).ShouldBe(expected);

	[Theory]
	[InlineData(21, "vingt-et-un")]
	[InlineData(71, "soixante-et-onze")]
	[InlineData(80, "quatre-vingts")]
	[InlineData(81, "quatre-vingt-un")]
	[InlineData(99, "quatre-vingt-dix-neuf")]
	[InlineData(100, "cent")]
	[InlineData(200, "deux cents")]
	[InlineData(1000000, "un million")]
	[InlineData(2000000, "deux millions")]
	[InlineData(-5, "moins cinq")]
	public void French(long number, string expected) =>
		Languages.French.NumberInWords(number).ShouldBe(expected);

	[Theory]
	[InlineData(0, "null")]
	[InlineData(21, "ein\u00adund\u00adzwanzig")]
	[InlineData(100, "ein\u00adhundert")]
	[InlineData(1234, "ein\u00adtausend\u00adzwei\u00adhundert\u00advier\u00adund\u00addreißig")]
	[InlineData(1000000, "eine Million")]
	[InlineData(2000000, "zwei Millionen")]
	public void German_KeepsTheSoftHyphensOfTheData(long number, string expected) =>
		Languages.German.NumberInWords(number).ShouldBe(expected);

	[Theory]
	[InlineData(21, "двадцать один")]
	[InlineData(1000, "одна тысяча")]
	[InlineData(2024, "две тысячи двадцать четыре")]
	[InlineData(2000000, "два миллиона")]
	public void Russian(long number, string expected) =>
		Languages.Russian.NumberInWords(number).ShouldBe(expected);

	[Theory]
	[InlineData(21, "είκοσι ένα")]
	[InlineData(200, "διακόσια")]
	[InlineData(2000000, "δύο εκατομμύρια")]
	public void Greek(long number, string expected) =>
		Languages.Greek.NumberInWords(number).ShouldBe(expected);

	[Theory]
	[InlineData(21, "二十一")]
	[InlineData(100, "百")]
	[InlineData(1234, "千二百三十四")]
	[InlineData(1000000, "百万")]
	public void Japanese(long number, string expected) =>
		Languages.Japanese.NumberInWords(number).ShouldBe(expected);

	[Theory]
	[InlineData(21, "二十一")]
	[InlineData(101, "一百〇一")]
	[InlineData(1234, "一千二百三十四")]
	[InlineData(-5, "负五")]
	public void Chinese(long number, string expected) =>
		Languages.Chinese.NumberInWords(number).ShouldBe(expected);

	[Theory]
	[InlineData(0, "공")]
	[InlineData(21, "이십일")]
	[InlineData(1234, "천이백삼십사")]
	public void Korean_DefaultIsSinoKorean(long number, string expected) =>
		Languages.Korean.NumberInWords(number).ShouldBe(expected);

	[Fact]
	public void Korean_NativeRuleSet() =>
		Languages.Korean.NumberInWords(21, "spellout-cardinal-native").ShouldBe("스물하나");

	[Fact]
	public void Korean_SinoKoreanRuleSet() =>
		Languages.Korean.NumberInWords(21, "spellout-cardinal-sinokorean").ShouldBe("이십일");

	[Theory]
	[InlineData(1, "одна")]
	[InlineData(2, "две")]
	[InlineData(21, "двадцать одна")]
	public void Russian_FeminineRuleSet(long number, string expected) =>
		Languages.Russian.NumberInWords(number, "spellout-cardinal-feminine").ShouldBe(expected);

	[Theory]
	[InlineData(2, "two")]
	[InlineData(1999, "nineteen ninety-nine")]
	public void English_YearRuleSet(long number, string expected) =>
		Languages.English.NumberInWords(number, "spellout-numbering-year").ShouldBe(expected);

	[Fact]
	public void English_VerboseRuleSetAddsAnd() =>
		Languages
			.English.NumberInWords(1234567, "spellout-cardinal-verbose")
			.ShouldBe(
				"one million, two hundred and thirty-four thousand, five hundred and sixty-seven"
			);

	[Fact]
	public void Japanese_YearRuleSetSpellsDigitByDigit() =>
		Languages.Japanese.NumberInWords(2024, "spellout-numbering-year").ShouldBe("二〇二四");

	[Fact]
	public void French_NegativeNumberingRuleSetStillSaysMinus() =>
		Languages.French.NumberInWords(-5, "spellout-numbering").ShouldBe("moins cinq");

	[Fact]
	public void French_PluralWordsFollowTheQuotient()
	{
		Languages.French.NumberInWords(1000000).ShouldBe("un million");
		Languages.French.NumberInWords(3000000).ShouldBe("trois millions");
	}

	[Theory]
	[InlineData("en", "9,223,372,036,854,775,807")]
	[InlineData("de", "9.223.372.036.854.775.807")]
	[InlineData("ru", "9 223 372 036 854 775 807")]
	[InlineData("fr", "9 223 372 036 854 775 807")]
	public void LongMaxValue_FallsBackToGroupedDigits(string code, string expected) =>
		Languages.Get(code).NumberInWords(long.MaxValue).ShouldBe(expected);

	[Theory]
	[InlineData("en")]
	[InlineData("fr")]
	[InlineData("de")]
	[InlineData("ru")]
	[InlineData("el")]
	[InlineData("ja")]
	[InlineData("ko")]
	[InlineData("zh")]
	public void EveryRuleSet_SpellsExtremeNumbersWithoutFailing(string code) =>
		RuleSetSweep.Failures(Languages.Get(code)).ShouldBeEmpty();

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
