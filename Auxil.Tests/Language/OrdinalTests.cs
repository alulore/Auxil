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
	[InlineData(21, "ein\u00adund\u00adzwanzigste")]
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

	[Fact]
	public void Russian_InDigitsHasNoSuffixInTheBaseRuleSet() =>
		Languages.Russian.OrdinalNumber(21).ShouldBe("21");

	[Fact]
	public void Russian_InDigitsWithAGender() =>
		Languages.Russian.NumberInWords(21, "digits-ordinal-masculine").ShouldBe("21-й");

	[Fact]
	public void MissingOrdinalWords_ThrowNotSupported()
	{
		Languages.French.SupportsOrdinalWords.ShouldBeFalse();
		Should
			.Throw<NotSupportedException>(() => Languages.French.OrdinalInWords(1))
			.Message.ShouldContain("spellout-ordinal");
	}

	[Fact]
	public void MissingOrdinalDigits_ThrowNotSupported()
	{
		Languages.German.SupportsOrdinalNumber.ShouldBeFalse();
		Should
			.Throw<NotSupportedException>(() => Languages.German.OrdinalNumber(1))
			.Message.ShouldContain("digits-ordinal");
	}

	[Theory]
	[InlineData("en", true, true)]
	[InlineData("fr", false, true)]
	[InlineData("de", true, false)]
	[InlineData("ru", false, true)]
	[InlineData("el", false, true)]
	[InlineData("ja", true, true)]
	[InlineData("ko", false, true)]
	[InlineData("zh", true, true)]
	public void Supports_ReportsWhatTheDataHas(string code, bool words, bool digits)
	{
		Languages.Get(code).SupportsOrdinalWords.ShouldBe(words);
		Languages.Get(code).SupportsOrdinalNumber.ShouldBe(digits);
	}
}
