using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Counting words, unique words and word frequencies.</summary>
public sealed class WordStatisticsTests
{
	[Theory]
	[InlineData("hello world", 2)]
	[InlineData("hello  world", 2)]
	[InlineData("hello, world!", 2)]
	[InlineData("", 0)]
	[InlineData("   ", 0)]
	[InlineData("hello-world", 1)]
	[InlineData("hello123", 1)]
	[InlineData("hello 0", 2)]
	[InlineData("a - b", 2)]
	[InlineData("well—maybe", 2)]
	public void CountWords_CountsWords(string text, int expected) =>
		Languages.English.CountWords(text).ShouldBe(expected);

	[Theory]
	[InlineData("hello hello world", 2)]
	[InlineData("Hello hello HELLO", 1)]
	[InlineData("rock-n-roll ' -", 1)]
	[InlineData("don't don’t Don't", 1)]
	[InlineData("", 0)]
	public void CountUniqueWords_IgnoresCase(string text, int expected) =>
		Languages.English.CountUniqueWords(text).ShouldBe(expected);

	[Fact]
	public void CountUniqueWords_UsesTheLanguageCultureNotTheCurrentOne() =>
		CultureScope.Run("tr-TR", () => Languages.English.CountUniqueWords("I i")).ShouldBe(1);

	[Fact]
	public void WordFrequency_CountsOccurrences() =>
		Languages
			.English.WordFrequency("the cat and the dog")
			.ShouldBe(
				new Dictionary<string, int>
				{
					["the"] = 2,
					["cat"] = 1,
					["and"] = 1,
					["dog"] = 1,
				}
			);

	[Fact]
	public void WordFrequency_IgnoresCase() =>
		Languages.English.WordFrequency("The cat the")["the"].ShouldBe(2);

	[Fact]
	public void WordFrequency_DropsApostrophesAroundAWord() =>
		Languages
			.English.WordFrequency("'tis Jones' Jones ‘curly’")
			.ShouldBe(
				new Dictionary<string, int>
				{
					["tis"] = 1,
					["jones"] = 2,
					["curly"] = 1,
				}
			);

	[Fact]
	public void WordFrequency_KeepsApostrophesInsideAWordAndMakesThemPlain() =>
		Languages
			.English.WordFrequency("Don’t don't")
			.ShouldBe(new Dictionary<string, int> { ["don't"] = 2 });

	[Fact]
	public void WordFrequency_LowerCasesWithTheLanguageCulture() =>
		CultureScope
			.Run("tr-TR", () => Languages.English.WordFrequency("I"))
			.ShouldBe(new Dictionary<string, int> { ["i"] = 1 });
}
