using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Korean particles chosen by the final consonant of the word or the reading of the number.</summary>
public sealed class KoreanParticleTests
{
	private static Korean Korean => Languages.Korean;

	[Fact]
	public void Topic()
	{
		Cases.Each(
			(string word, string expected) => Korean.Topic(word).ShouldBe(expected),
			[
				("마렌", "마렌은"),
				("조리", "조리는"),
				("집", "집은"),
				("물", "물은"),
				("3", "3은"),
				("2", "2는"),
				("1", "1은"),
				("4", "4는"),
				("5", "5는"),
				("6", "6은"),
				("9", "9는"),
				("0", "0은"),
				("Kim", "Kim은(는)"),
				("10", "10은"),
				("20", "20은"),
				("100", "100은"),
				("1000", "1000은"),
				("10000", "10000은"),
				("100000", "100000은"),
				("100000000", "100000000은"),
				("1000000000000", "1000000000000는"),
				("1,000", "1,000은"),
				("12", "12는"),
				("007", "007은"),
				("000", "000은"),
				("3.5", "3.5는"),
				("10.0", "10.0은"),
				("Room 101", "Room 101은"),
			]
		);

		string decomposed = "서울";
		Korean.Direction(decomposed).ShouldBe(decomposed + "로");

		Korean.Topic("Kim😀").ShouldBe("Kim😀은(는)");
		Korean.Topic("마́").ShouldBe("마́은(는)");

		Cases.Each(
			(string word) => Should.Throw<ArgumentException>(() => Korean.Topic(word)),
			["", "  "]
		);
	}

	[Fact]
	public void ChoosesByTheFinalSound()
	{
		Cases.Each(
			(string word, string expected) => Korean.Subject(word).ShouldBe(expected),
			[("마렌", "마렌이"), ("조리", "조리가"), ("Kim", "Kim이(가)")]
		);

		Cases.Each(
			(string word, string expected) => Korean.Object(word).ShouldBe(expected),
			[("마렌", "마렌을"), ("조리", "조리를"), ("Kim", "Kim을(를)")]
		);

		Cases.Each(
			(string word, string expected) => Korean.Or(word).ShouldBe(expected),
			[("마렌", "마렌이나"), ("조리", "조리나"), ("Kim", "Kim(이)나")]
		);

		Cases.Each(
			(string word, string expected) => Korean.AndInformal(word).ShouldBe(expected),
			[("마렌", "마렌이랑"), ("조리", "조리랑"), ("Kim", "Kim(이)랑")]
		);
	}

	[Fact]
	public void And_TakesTheConsonantFormAfterAConsonant() =>
		Cases.Each(
			(string word, string expected) => Korean.And(word).ShouldBe(expected),
			[("마렌", "마렌과"), ("조리", "조리와"), ("3", "3과"), ("Kim", "Kim와(과)")]
		);

	[Fact]
	public void With_IsTheSameAsAnd() =>
		Cases.Each(
			(string word, string expected) => Korean.With(word).ShouldBe(expected),
			[("마렌", "마렌과"), ("조리", "조리와")]
		);

	[Fact]
	public void Direction()
	{
		Cases.Each(
			(string word, string expected) => Korean.Direction(word).ShouldBe(expected),
			[
				("집", "집으로"),
				("서울", "서울로"),
				("물", "물로"),
				("마리", "마리로"),
				("1", "1로"),
				("7", "7로"),
				("8", "8로"),
				("3", "3으로"),
				("6", "6으로"),
				("0", "0으로"),
				("10", "10으로"),
				("Kim", "Kim(으)로"),
			]
		);

		Korean.Direction("1" + new string('0', 51)).ShouldBe("1" + new string('0', 51) + "으로");
		Korean.Direction("1" + new string('0', 52)).ShouldBe("1" + new string('0', 52) + "(으)로");
	}
}
