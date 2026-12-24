using Auxil.Language.Generated;

namespace Auxil.Tests.Language;

/// <summary>The generated Unicode property tables and CLDR lists.</summary>
public sealed class BreakDataTests
{
	[Fact]
	public void WordBreakTable_Works()
	{
		Cases.Each(
			(char value, string expected) =>
				((WordBreakClass)(WordBreakTable.Of(value) & ~WordBreakTable.FLAG))
					.ToString()
					.ShouldBe(expected),
			[
				('a', "ALetter"),
				('5', "Numeric"),
				('\'', "SingleQuote"),
				('"', "DoubleQuote"),
				('.', "MidNumLet"),
				(',', "MidNum"),
				(':', "MidLetter"),
				('_', "ExtendNumLet"),
				(' ', "WSegSpace"),
				('\n', "LF"),
				('’', "MidNumLet"),
				('א', "HebrewLetter"),
				('ア', "Katakana"),
				('‍', "ZWJ"),
				('-', "Other"),
				('一', "Other"),
			]
		);

		WordBreakTable.Of(0x10ffff).ShouldBe((byte)0);
		((WordBreakClass)(WordBreakTable.Of(0x1f1e6) & ~WordBreakTable.FLAG)).ShouldBe(
			WordBreakClass.RegionalIndicator
		);
		(WordBreakTable.Of(0x1f600) & WordBreakTable.FLAG).ShouldBe(WordBreakTable.FLAG);
		(WordBreakTable.Of('a') & WordBreakTable.FLAG).ShouldBe(0);
	}

	[Fact]
	public void SentenceBreakTable_ClassifiesCodePoints() =>
		Cases.Each(
			(char value, string expected) =>
				((SentenceBreakClass)SentenceBreakTable.Of(value)).ToString().ShouldBe(expected),
			[
				('.', "ATerm"),
				('?', "STerm"),
				('a', "Lower"),
				('A', "Upper"),
				(' ', "Sp"),
				('"', "Close"),
				('5', "Numeric"),
				('-', "SContinue"),
				('一', "OLetter"),
				('\x2029', "Sep"),
			]
		);

	[Fact]
	public void SentenceSuppressions_Works()
	{
		Cases.Each(
			(string code, string abbreviation) =>
				SentenceSuppressions.For(code).ShouldContain(abbreviation),
			[
				("en", "Mr."),
				("en", "Dr."),
				("en", "e.g."),
				("de", "z.B."),
				("fr", "M."),
				("ru", "ул."),
			]
		);

		Cases.Each(
			(string code) => SentenceSuppressions.For(code).ShouldBeEmpty(),
			["ko", "ja", "zh", "el", "xx"]
		);
	}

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
