using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Korean particles chosen by the final consonant of the word or the reading of the number.</summary>
public sealed class KoreanParticleTests
{
	private static Korean Korean => Languages.Korean;

	[Theory]
	[InlineData("마렌", "마렌은")]
	[InlineData("조리", "조리는")]
	[InlineData("집", "집은")]
	[InlineData("물", "물은")]
	[InlineData("3", "3은")]
	[InlineData("2", "2는")]
	[InlineData("1", "1은")]
	[InlineData("4", "4는")]
	[InlineData("5", "5는")]
	[InlineData("6", "6은")]
	[InlineData("9", "9는")]
	[InlineData("0", "0은")]
	[InlineData("Kim", "Kim은(는)")]
	public void Topic_ChoosesByTheFinalSound(string word, string expected) =>
		Korean.Topic(word).ShouldBe(expected);

	[Theory]
	[InlineData("마렌", "마렌이")]
	[InlineData("조리", "조리가")]
	[InlineData("Kim", "Kim이(가)")]
	public void Subject_ChoosesByTheFinalSound(string word, string expected) =>
		Korean.Subject(word).ShouldBe(expected);

	[Theory]
	[InlineData("마렌", "마렌을")]
	[InlineData("조리", "조리를")]
	[InlineData("Kim", "Kim을(를)")]
	public void Object_ChoosesByTheFinalSound(string word, string expected) =>
		Korean.Object(word).ShouldBe(expected);

	[Theory]
	[InlineData("마렌", "마렌과")]
	[InlineData("조리", "조리와")]
	[InlineData("3", "3과")]
	[InlineData("Kim", "Kim와(과)")]
	public void And_TakesTheConsonantFormAfterAConsonant(string word, string expected) =>
		Korean.And(word).ShouldBe(expected);

	[Theory]
	[InlineData("마렌", "마렌과")]
	[InlineData("조리", "조리와")]
	public void With_IsTheSameAsAnd(string word, string expected) =>
		Korean.With(word).ShouldBe(expected);

	[Theory]
	[InlineData("집", "집으로")]
	[InlineData("서울", "서울로")]
	[InlineData("물", "물로")]
	[InlineData("마리", "마리로")]
	[InlineData("1", "1로")]
	[InlineData("7", "7로")]
	[InlineData("8", "8로")]
	[InlineData("3", "3으로")]
	[InlineData("6", "6으로")]
	[InlineData("0", "0으로")]
	[InlineData("10", "10으로")]
	[InlineData("Kim", "Kim(으)로")]
	public void Direction_TakesRoAfterAVowelOrRieul(string word, string expected) =>
		Korean.Direction(word).ShouldBe(expected);

	[Theory]
	[InlineData("마렌", "마렌이나")]
	[InlineData("조리", "조리나")]
	[InlineData("Kim", "Kim(이)나")]
	public void Or_ChoosesByTheFinalSound(string word, string expected) =>
		Korean.Or(word).ShouldBe(expected);

	[Theory]
	[InlineData("마렌", "마렌이랑")]
	[InlineData("조리", "조리랑")]
	[InlineData("Kim", "Kim(이)랑")]
	public void AndInformal_ChoosesByTheFinalSound(string word, string expected) =>
		Korean.AndInformal(word).ShouldBe(expected);

	[Theory]
	[InlineData("10", "10은")]
	[InlineData("20", "20은")]
	[InlineData("100", "100은")]
	[InlineData("1000", "1000은")]
	[InlineData("10000", "10000은")]
	[InlineData("100000", "100000은")]
	[InlineData("100000000", "100000000은")]
	[InlineData("1000000000000", "1000000000000는")]
	[InlineData("1,000", "1,000은")]
	[InlineData("12", "12는")]
	[InlineData("007", "007은")]
	[InlineData("000", "000은")]
	[InlineData("3.5", "3.5는")]
	[InlineData("10.0", "10.0은")]
	[InlineData("Room 101", "Room 101은")]
	public void Topic_ReadsANumberByItsLastSpokenUnit(string word, string expected) =>
		Korean.Topic(word).ShouldBe(expected);

	[Fact]
	public void Direction_UsesTheLastNamedUnitOfALargeNumber() =>
		Korean.Direction("1" + new string('0', 51)).ShouldBe("1" + new string('0', 51) + "으로");

	[Fact]
	public void Direction_FallsBackToTheCombinedFormBeyondTheNamedUnits() =>
		Korean.Direction("1" + new string('0', 52)).ShouldBe("1" + new string('0', 52) + "(으)로");

	[Fact]
	public void Topic_AcceptsDecomposedJamo()
	{
		string decomposed = "서울";
		Korean.Direction(decomposed).ShouldBe(decomposed + "로");
	}

	[Fact]
	public void Topic_TreatsAFinalGraphemeThatIsNotASyllableAsUnknown() =>
		Korean.Topic("Kim😀").ShouldBe("Kim😀은(는)");

	[Fact]
	public void Topic_TreatsAHangulSyllableWithAMarkAsUnknown() =>
		Korean.Topic("마́").ShouldBe("마́은(는)");

	[Theory]
	[InlineData("")]
	[InlineData("  ")]
	public void Topic_RejectsAnEmptyWord(string word) =>
		Should.Throw<ArgumentException>(() => Korean.Topic(word));
}
