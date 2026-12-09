using Auxil.Language.Generated;

namespace Auxil.Tests.Language;

/// <summary>The generated Unicode property tables and CLDR lists.</summary>
public sealed class BreakDataTests
{
	[Theory]
	[InlineData('a', "ALetter")]
	[InlineData('5', "Numeric")]
	[InlineData('\'', "SingleQuote")]
	[InlineData('"', "DoubleQuote")]
	[InlineData('.', "MidNumLet")]
	[InlineData(',', "MidNum")]
	[InlineData(':', "MidLetter")]
	[InlineData('_', "ExtendNumLet")]
	[InlineData(' ', "WSegSpace")]
	[InlineData('\n', "LF")]
	[InlineData('’', "MidNumLet")]
	[InlineData('א', "HebrewLetter")]
	[InlineData('ア', "Katakana")]
	[InlineData('‍', "ZWJ")]
	[InlineData('-', "Other")]
	[InlineData('一', "Other")]
	public void WordBreakTable_ClassifiesCodePoints(char value, string expected) =>
		((WordBreakClass)(WordBreakTable.Of(value) & ~WordBreakTable.FLAG))
			.ToString()
			.ShouldBe(expected);

	[Fact]
	public void WordBreakTable_ClassifiesAtTheTopOfUnicode() =>
		WordBreakTable.Of(0x10ffff).ShouldBe((byte)0);

	[Fact]
	public void WordBreakTable_ClassifiesSupplementaryCodePoints() =>
		((WordBreakClass)(WordBreakTable.Of(0x1f1e6) & ~WordBreakTable.FLAG)).ShouldBe(
			WordBreakClass.RegionalIndicator
		);

	[Fact]
	public void WordBreakTable_FlagsPictographs() =>
		(WordBreakTable.Of(0x1f600) & WordBreakTable.FLAG).ShouldBe(WordBreakTable.FLAG);

	[Fact]
	public void WordBreakTable_DoesNotFlagLetters() =>
		(WordBreakTable.Of('a') & WordBreakTable.FLAG).ShouldBe(0);

	[Theory]
	[InlineData('.', "ATerm")]
	[InlineData('?', "STerm")]
	[InlineData('a', "Lower")]
	[InlineData('A', "Upper")]
	[InlineData(' ', "Sp")]
	[InlineData('"', "Close")]
	[InlineData('5', "Numeric")]
	[InlineData('-', "SContinue")]
	[InlineData('一', "OLetter")]
	[InlineData('\x2029', "Sep")]
	public void SentenceBreakTable_ClassifiesCodePoints(char value, string expected) =>
		((SentenceBreakClass)SentenceBreakTable.Of(value)).ToString().ShouldBe(expected);

	[Theory]
	[InlineData("en", "Mr.")]
	[InlineData("en", "Dr.")]
	[InlineData("en", "e.g.")]
	[InlineData("de", "z.B.")]
	[InlineData("fr", "M.")]
	[InlineData("ru", "ул.")]
	public void SentenceSuppressions_HoldTheCommonAbbreviations(string code, string abbreviation) =>
		SentenceSuppressions.For(code).ShouldContain(abbreviation);

	[Theory]
	[InlineData("ko")]
	[InlineData("ja")]
	[InlineData("zh")]
	[InlineData("el")]
	[InlineData("xx")]
	public void SentenceSuppressions_AreEmptyWhereCldrHasNone(string code) =>
		SentenceSuppressions.For(code).ShouldBeEmpty();

	[Fact]
	public void EnglishStopWords_AreSortedLowerCaseAndHaveTheCommonOnes()
	{
		string[] words = EnglishStopWords.Words;

		words.ShouldBe(words.Order(StringComparer.Ordinal).ToArray());
		words.ShouldContain("the");
		words.ShouldContain("don't");
		words.Length.ShouldBeGreaterThanOrEqualTo(150);
	}
}
