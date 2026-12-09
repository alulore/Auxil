using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>How alike two lines are, and the content words behind it.</summary>
public sealed class SimilarityTests
{
	[Fact]
	public void Similarity_IsOneForIdenticalLines() =>
		Languages.English.Similarity("Grand weather today.", "Grand weather today.").ShouldBe(1.0);

	[Fact]
	public void Similarity_IsHighForTheSameWordsInAnotherOrder() =>
		Languages
			.English.Similarity("Grand weather today.", "Weather's grand today.")
			.ShouldBe(5.0 / 6.0, 1e-9);

	[Fact]
	public void Similarity_IgnoresStopWordsAndEndings() =>
		Languages.English.Similarity("The boats are in.", "A boat is in.").ShouldBe(1.0);

	[Fact]
	public void Similarity_IsLowForUnrelatedLines() =>
		Languages
			.English.Similarity("Where is the blacksmith?", "Quantum physics is hard.")
			.ShouldBeLessThan(0.2);

	[Fact]
	public void Similarity_MixesSetOverlapAndOrder() =>
		Languages
			.English.Similarity("red apple pie", "red apple tart")
			.ShouldBe(0.5 * 0.5 + 0.5 * (2.0 / 3.0), 1e-9);

	[Fact]
	public void Similarity_ScoresTheSameWordsInAnotherOrderBelowOne() =>
		Languages.English.Similarity("red apple", "apple red").ShouldBe(0.75, 1e-9);

	[Fact]
	public void Similarity_IsSymmetric() =>
		Languages
			.English.Similarity("The old blacksmith mends swords", "Swords are mended by the smith")
			.ShouldBe(
				Languages.English.Similarity(
					"Swords are mended by the smith",
					"The old blacksmith mends swords"
				),
				1e-12
			);

	[Fact]
	public void Similarity_IgnoresCase() =>
		Languages.English.Similarity("GRAND WEATHER", "grand weather").ShouldBe(1.0);

	[Theory]
	[InlineData("", "", 1.0)]
	[InlineData("the", "a is", 1.0)]
	[InlineData("", "weather", 0.0)]
	[InlineData("weather", "", 0.0)]
	[InlineData("the", "weather", 0.0)]
	public void Similarity_HandlesLinesWithoutContentWords(string a, string b, double expected) =>
		Languages.English.Similarity(a, b).ShouldBe(expected);

	[Theory]
	[InlineData("The boats are running quickly", new[] { "boat", "run", "quick" })]
	[InlineData("Weather's grand today", new[] { "weather", "grand", "today" })]
	[InlineData("I don't know what you mean", new[] { "know", "mean" })]
	[InlineData("The AND of", new string[0])]
	public void ContentWords_LowerCaseRemoveStopWordsAndStem(string text, string[] expected) =>
		Languages.English.ContentWords(text).ShouldBe(expected);

	[Theory]
	[InlineData("de", "Der Hund läuft", new[] { "der", "hund", "läuft" })]
	[InlineData("fr", "Le Chat dort", new[] { "le", "chat", "dort" })]
	[InlineData("ru", "Привет МИР", new[] { "привет", "мир" })]
	public void ContentWords_OnlyLowerCaseOtherLanguages(
		string code,
		string text,
		string[] expected
	) => Languages.Get(code).ContentWords(text).ShouldBe(expected);
}
