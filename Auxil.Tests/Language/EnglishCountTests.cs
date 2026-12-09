using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Counts with a noun, in digits and in words, and rough amounts.</summary>
public sealed class EnglishCountTests
{
	[Theory]
	[InlineData(1, "1 wolf")]
	[InlineData(3, "3 wolves")]
	[InlineData(0, "0 wolves")]
	[InlineData(1000, "1,000 wolves")]
	[InlineData(1234567, "1,234,567 wolves")]
	[InlineData(-1, "-1 wolf")]
	[InlineData(-5, "-5 wolves")]
	public void Count_WritesDigits(long count, string expected) =>
		Languages.English.Count(count, "wolf").ShouldBe(expected);

	[Theory]
	[InlineData(1, "one wolf")]
	[InlineData(3, "three wolves")]
	[InlineData(0, "no wolves")]
	[InlineData(21, "twenty-one wolves")]
	[InlineData(100, "one hundred wolves")]
	[InlineData(-2, "minus two wolves")]
	public void CountInWords_WritesWords(long count, string expected) =>
		Languages.English.CountInWords(count, "wolf").ShouldBe(expected);

	[Theory]
	[InlineData(2, "child", "2 children")]
	[InlineData(1, "city", "1 city")]
	[InlineData(7, "city", "7 cities")]
	[InlineData(2, "fishing boat", "2 fishing boats")]
	public void Count_UsesPluralRules(long count, string noun, string expected) =>
		Languages.English.Count(count, noun).ShouldBe(expected);

	[Fact]
	public void CountInWords_ZeroUsesThePlural() =>
		Languages.English.CountInWords(0, "child").ShouldBe("no children");

	[Fact]
	public void Count_RejectsEmptyNoun() =>
		Should.Throw<ArgumentException>(() => Languages.English.Count(2, ""));

	[Fact]
	public void CountInWords_RejectsEmptyNounEvenForZero() =>
		Should.Throw<ArgumentException>(() => Languages.English.CountInWords(0, " "));

	[Theory]
	[InlineData(0, "none")]
	[InlineData(1, "one")]
	[InlineData(2, "a couple")]
	[InlineData(3, "a few")]
	[InlineData(4, "a few")]
	[InlineData(5, "several")]
	[InlineData(9, "several")]
	[InlineData(10, "about a dozen")]
	[InlineData(14, "about a dozen")]
	[InlineData(15, "over a dozen")]
	[InlineData(19, "over a dozen")]
	[InlineData(20, "dozens")]
	[InlineData(99, "dozens")]
	[InlineData(100, "hundreds")]
	[InlineData(999, "hundreds")]
	[InlineData(1000, "thousands")]
	[InlineData(999999, "thousands")]
	[InlineData(1000000, "millions")]
	[InlineData(long.MaxValue, "millions")]
	public void Roughly_Bands(long count, string expected) =>
		Languages.English.Roughly(count).ShouldBe(expected);

	[Theory]
	[InlineData(0, "no wolves")]
	[InlineData(1, "one wolf")]
	[InlineData(2, "a couple of wolves")]
	[InlineData(3, "a few wolves")]
	[InlineData(7, "several wolves")]
	[InlineData(12, "about a dozen wolves")]
	[InlineData(17, "over a dozen wolves")]
	[InlineData(40, "dozens of wolves")]
	[InlineData(400, "hundreds of wolves")]
	[InlineData(4000, "thousands of wolves")]
	[InlineData(4000000, "millions of wolves")]
	public void RoughlyWithNoun_Bands(long count, string expected) =>
		Languages.English.Roughly(count, "wolf").ShouldBe(expected);

	[Fact]
	public void RoughlyWithNoun_UsesIrregularPlurals() =>
		Languages.English.Roughly(300, "child").ShouldBe("hundreds of children");

	[Fact]
	public void Roughly_RejectsNegativeCount() =>
		Should.Throw<ArgumentOutOfRangeException>(() => Languages.English.Roughly(-1));

	[Fact]
	public void RoughlyWithNoun_RejectsNegativeCount() =>
		Should.Throw<ArgumentOutOfRangeException>(() => Languages.English.Roughly(-1, "wolf"));

	[Fact]
	public void RoughlyWithNoun_RejectsEmptyNoun() =>
		Should.Throw<ArgumentException>(() => Languages.English.Roughly(1, ""));
}
