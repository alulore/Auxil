using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Ordinals in words and in digits, and what happens where a language has none.</summary>
public sealed class OrdinalTests
{
	[Theory]
	[InlineData(1, "first")]
	[InlineData(2, "second")]
	[InlineData(12, "twelfth")]
	[InlineData(20, "twentieth")]
	[InlineData(21, "twenty-first")]
	[InlineData(100, "one hundredth")]
	[InlineData(101, "one hundred first")]
	[InlineData(1234, "one thousand two hundred thirty-fourth")]
	public void English_InWords(long number, string expected) =>
		Languages.English.OrdinalInWords(number).ShouldBe(expected);

	[Theory]
	[InlineData(1, "1st")]
	[InlineData(2, "2nd")]
	[InlineData(3, "3rd")]
	[InlineData(4, "4th")]
	[InlineData(11, "11th")]
	[InlineData(12, "12th")]
	[InlineData(13, "13th")]
	[InlineData(21, "21st")]
	[InlineData(22, "22nd")]
	[InlineData(23, "23rd")]
	[InlineData(101, "101st")]
	[InlineData(111, "111th")]
	[InlineData(112, "112th")]
	[InlineData(1000, "1,000th")]
	[InlineData(-1, "−1st")]
	public void English_InDigits(long number, string expected) =>
		Languages.English.OrdinalNumber(number).ShouldBe(expected);

	[Theory]
	[InlineData(1, "1er")]
	[InlineData(2, "2e")]
	[InlineData(21, "21e")]
	public void French_InDigits(long number, string expected) =>
		Languages.French.OrdinalNumber(number).ShouldBe(expected);

	[Fact]
	public void French_InWordsNeedsAGenderedRuleSet()
	{
		Languages.French.NumberInWords(1, "spellout-ordinal-masculine").ShouldBe("premier");
		Languages.French.NumberInWords(1, "spellout-ordinal-feminine").ShouldBe("première");
	}

	[Theory]
	[InlineData(1, "erste")]
	[InlineData(21, "einundzwanzigste")]
	public void German_InWords(long number, string expected) =>
		Languages.German.OrdinalInWords(number).ShouldBe(expected);

	[Fact]
	public void Japanese_InWordsAndDigits()
	{
		Languages.Japanese.OrdinalInWords(21).ShouldBe("第二十一");
		Languages.Japanese.OrdinalNumber(21).ShouldBe("第21");
	}

	[Fact]
	public void Chinese_InWordsAndDigits()
	{
		Languages.Chinese.OrdinalInWords(21).ShouldBe("第二十一");
		Languages.Chinese.OrdinalNumber(1000).ShouldBe("第1,000");
	}

	[Fact]
	public void Korean_InDigits() => Languages.Korean.OrdinalNumber(3).ShouldBe("3번째");

	[Theory]
	[InlineData(1, "1-й")]
	[InlineData(21, "21-й")]
	[InlineData(1000, "1 000-й")]
	public void Russian_InDigitsUsesTheMasculineSet(long number, string expected) =>
		Languages.Russian.OrdinalNumber(number).ShouldBe(expected);

	[Theory]
	[InlineData(1, "1ος")]
	[InlineData(21, "21ος")]
	[InlineData(1000, "1.000ος")]
	public void Greek_InDigitsIsHandWritten(long number, string expected) =>
		Languages.Greek.OrdinalNumber(number).ShouldBe(expected);

	[Theory]
	[InlineData("en")]
	[InlineData("fr")]
	[InlineData("de")]
	[InlineData("ru")]
	[InlineData("el")]
	[InlineData("ja")]
	[InlineData("ko")]
	[InlineData("zh")]
	public void OrdinalNumber_AlwaysCarriesAMarker(string code) =>
		Languages.Get(code).OrdinalNumber(21).ShouldNotBe("21");

	[Fact]
	public void Russian_InDigitsWithAGender() =>
		Languages.Russian.NumberInWords(21, "digits-ordinal-masculine").ShouldBe("21-й");

	[Theory]
	[InlineData("fr", 1, "premier")]
	[InlineData("fr", 21, "vingt-et-unième")]
	[InlineData("ru", 1, "первый")]
	[InlineData("el", 1, "πρώτος")]
	[InlineData("ko", 1, "첫째")]
	public void OrdinalInWords_FallsBackToTheMasculineOrFirstSet(
		string code,
		long number,
		string expected
	) => Languages.Get(code).OrdinalInWords(number).ShouldBe(expected);

	[Fact]
	public void OrdinalInWords_GenderedSetsStayReachable() =>
		Languages.French.NumberInWords(1, "spellout-ordinal-feminine").ShouldBe("première");

	[Theory]
	[InlineData(1, "1.")]
	[InlineData(21, "21.")]
	[InlineData(1000, "1.000.")]
	[InlineData(1234567, "1.234.567.")]
	[InlineData(-3, "-3.")]
	public void German_OrdinalNumberIsTheNumberWithAFullStop(long number, string expected) =>
		Languages.German.OrdinalNumber(number).ShouldBe(expected);

	[Theory]
	[InlineData("en")]
	[InlineData("fr")]
	[InlineData("de")]
	[InlineData("ru")]
	[InlineData("el")]
	[InlineData("ja")]
	[InlineData("ko")]
	[InlineData("zh")]
	public void EveryLanguage_HasBothOrdinals(string code)
	{
		Languages.Get(code).OrdinalInWords(3).ShouldNotBeNullOrEmpty();
		Languages.Get(code).OrdinalNumber(3).ShouldContain("3");
	}
}
