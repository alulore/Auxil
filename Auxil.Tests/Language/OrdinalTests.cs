using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Ordinals in words and in digits, and what happens where a language has none.</summary>
public sealed class OrdinalTests
{
	[Fact]
	public void English()
	{
		Cases.Each(
			(long number, string expected) =>
				Languages.English.OrdinalInWords(number).ShouldBe(expected),
			[
				(1, "first"),
				(2, "second"),
				(12, "twelfth"),
				(20, "twentieth"),
				(21, "twenty-first"),
				(100, "one hundredth"),
				(101, "one hundred first"),
				(1234, "one thousand two hundred thirty-fourth"),
			]
		);

		Cases.Each(
			(long number, string expected) =>
				Languages.English.OrdinalNumber(number).ShouldBe(expected),
			[
				(1, "1st"),
				(2, "2nd"),
				(3, "3rd"),
				(4, "4th"),
				(11, "11th"),
				(12, "12th"),
				(13, "13th"),
				(21, "21st"),
				(22, "22nd"),
				(23, "23rd"),
				(101, "101st"),
				(111, "111th"),
				(112, "112th"),
				(1000, "1,000th"),
				(-1, "−1st"),
			]
		);
	}

	[Fact]
	public void French()
	{
		Cases.Each(
			(long number, string expected) =>
				Languages.French.OrdinalNumber(number).ShouldBe(expected),
			[(1, "1er"), (2, "2e"), (21, "21e")]
		);

		Languages.French.NumberInWords(1, "spellout-ordinal-masculine").ShouldBe("premier");
		Languages.French.NumberInWords(1, "spellout-ordinal-feminine").ShouldBe("première");
	}

	[Fact]
	public void German()
	{
		Cases.Each(
			(long number, string expected) =>
				Languages.German.OrdinalInWords(number).ShouldBe(expected),
			[(1, "erste"), (21, "einundzwanzigste")]
		);

		Cases.Each(
			(long number, string expected) =>
				Languages.German.OrdinalNumber(number).ShouldBe(expected),
			[(1, "1."), (21, "21."), (1000, "1.000."), (1234567, "1.234.567."), (-3, "-3.")]
		);
	}

	[Fact]
	public void InWordsAndDigits()
	{
		Languages.Japanese.OrdinalInWords(21).ShouldBe("第二十一");
		Languages.Japanese.OrdinalNumber(21).ShouldBe("第21");

		Languages.Chinese.OrdinalInWords(21).ShouldBe("第二十一");
		Languages.Chinese.OrdinalNumber(1000).ShouldBe("第1,000");
	}

	[Fact]
	public void Korean_InDigits() => Languages.Korean.OrdinalNumber(3).ShouldBe("3번째");

	[Fact]
	public void Russian()
	{
		Cases.Each(
			(long number, string expected) =>
				Languages.Russian.OrdinalNumber(number).ShouldBe(expected),
			[(1, "1-й"), (21, "21-й"), (1000, "1 000-й")]
		);

		Languages.Russian.NumberInWords(21, "digits-ordinal-masculine").ShouldBe("21-й");
	}

	[Fact]
	public void Greek_InDigitsIsHandWritten() =>
		Cases.Each(
			(long number, string expected) =>
				Languages.Greek.OrdinalNumber(number).ShouldBe(expected),
			[(1, "1ος"), (21, "21ος"), (1000, "1.000ος")]
		);

	[Fact]
	public void OrdinalNumber_AlwaysCarriesAMarker() =>
		Cases.Each(
			(string code) => Languages.Get(code).OrdinalNumber(21).ShouldNotBe("21"),
			["en", "fr", "de", "ru", "el", "ja", "ko", "zh"]
		);

	[Fact]
	public void OrdinalInWords()
	{
		Cases.Each(
			(string code, long number, string expected) =>
				Languages.Get(code).OrdinalInWords(number).ShouldBe(expected),
			[
				("fr", 1, "premier"),
				("fr", 21, "vingt-et-unième"),
				("ru", 1, "первый"),
				("el", 1, "πρώτος"),
				("ko", 1, "첫째"),
			]
		);

		Languages.French.NumberInWords(1, "spellout-ordinal-feminine").ShouldBe("première");
	}

	[Fact]
	public void EveryLanguage_HasBothOrdinals() =>
		Cases.Each(
			(string code) =>
			{
				Languages.Get(code).OrdinalInWords(3).ShouldNotBeNullOrEmpty();
				Languages.Get(code).OrdinalNumber(3).ShouldContain("3");
			},
			["en", "fr", "de", "ru", "el", "ja", "ko", "zh"]
		);
}
