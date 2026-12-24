using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Counting words, unique words and word frequencies.</summary>
public sealed class WordStatisticsTests
{
	[Fact]
	public void CountWords_CountsWords() =>
		Cases.Each(
			(string text, int expected) => Languages.English.CountWords(text).ShouldBe(expected),
			[
				("hello world", 2),
				("hello  world", 2),
				("hello, world!", 2),
				("", 0),
				("   ", 0),
				("hello-world", 1),
				("hello123", 1),
				("hello 0", 2),
				("a - b", 2),
				("well—maybe", 2),
			]
		);

	[Fact]
	public void CountUniqueWords()
	{
		Cases.Each(
			(string text, int expected) =>
				Languages.English.CountUniqueWords(text).ShouldBe(expected),
			[
				("hello hello world", 2),
				("Hello hello HELLO", 1),
				("rock-n-roll ' -", 1),
				("don't don’t Don't", 1),
				("", 0),
			]
		);

		CultureScope.Run("tr-TR", () => Languages.English.CountUniqueWords("I i")).ShouldBe(1);
	}

	[Fact]
	public void WordFrequency()
	{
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
		Languages.English.WordFrequency("The cat the")["the"].ShouldBe(2);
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
		Languages
			.English.WordFrequency("Don’t don't")
			.ShouldBe(new Dictionary<string, int> { ["don't"] = 2 });
		CultureScope
			.Run("tr-TR", () => Languages.English.WordFrequency("I"))
			.ShouldBe(new Dictionary<string, int> { ["i"] = 1 });
	}
}
