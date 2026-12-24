using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Counts with a noun, in digits and in words, and rough amounts.</summary>
public sealed class EnglishCountTests
{
	[Fact]
	public void Count()
	{
		Cases.Each(
			(long count, string expected) =>
				Languages.English.Count(count, "wolf").ShouldBe(expected),
			[
				(1, "1 wolf"),
				(3, "3 wolves"),
				(0, "0 wolves"),
				(1000, "1,000 wolves"),
				(1234567, "1,234,567 wolves"),
				(-1, "-1 wolf"),
				(-5, "-5 wolves"),
			]
		);

		Cases.Each(
			(long count, string noun, string expected) =>
				Languages.English.Count(count, noun).ShouldBe(expected),
			[
				(2, "child", "2 children"),
				(1, "city", "1 city"),
				(7, "city", "7 cities"),
				(2, "fishing boat", "2 fishing boats"),
			]
		);

		Should.Throw<ArgumentException>(() => Languages.English.Count(2, ""));
	}

	[Fact]
	public void CountInWords()
	{
		Cases.Each(
			(long count, string expected) =>
				Languages.English.CountInWords(count, "wolf").ShouldBe(expected),
			[
				(1, "one wolf"),
				(3, "three wolves"),
				(0, "no wolves"),
				(21, "twenty-one wolves"),
				(100, "one hundred wolves"),
				(-2, "minus two wolves"),
			]
		);

		Languages.English.CountInWords(0, "child").ShouldBe("no children");
		Should.Throw<ArgumentException>(() => Languages.English.CountInWords(0, " "));
	}

	[Fact]
	public void Roughly()
	{
		Cases.Each(
			(long count, string expected) => Languages.English.Roughly(count).ShouldBe(expected),
			[
				(0, "none"),
				(1, "one"),
				(2, "a couple"),
				(3, "a few"),
				(4, "a few"),
				(5, "several"),
				(9, "several"),
				(10, "about a dozen"),
				(14, "about a dozen"),
				(15, "over a dozen"),
				(19, "over a dozen"),
				(20, "dozens"),
				(99, "dozens"),
				(100, "hundreds"),
				(999, "hundreds"),
				(1000, "thousands"),
				(999999, "thousands"),
				(1000000, "millions"),
				(long.MaxValue, "millions"),
			]
		);

		Should.Throw<ArgumentOutOfRangeException>(() => Languages.English.Roughly(-1));
	}

	[Fact]
	public void RoughlyWithNoun()
	{
		Cases.Each(
			(long count, string expected) =>
				Languages.English.Roughly(count, "wolf").ShouldBe(expected),
			[
				(0, "no wolves"),
				(1, "one wolf"),
				(2, "a couple of wolves"),
				(3, "a few wolves"),
				(7, "several wolves"),
				(12, "about a dozen wolves"),
				(17, "over a dozen wolves"),
				(40, "dozens of wolves"),
				(400, "hundreds of wolves"),
				(4000, "thousands of wolves"),
				(4000000, "millions of wolves"),
			]
		);

		Languages.English.Roughly(300, "child").ShouldBe("hundreds of children");
		Should.Throw<ArgumentOutOfRangeException>(() => Languages.English.Roughly(-1, "wolf"));
		Should.Throw<ArgumentException>(() => Languages.English.Roughly(1, ""));
	}
}
