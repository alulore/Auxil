using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>How alike two lines are, and the content words behind it.</summary>
public sealed class SimilarityTests
{
	[Fact]
	public void Similarity()
	{
		Languages.English.Similarity("Grand weather today.", "Grand weather today.").ShouldBe(1.0);
		Languages
			.English.Similarity("Grand weather today.", "Weather's grand today.")
			.ShouldBe(5.0 / 6.0, 1e-9);
		Languages.English.Similarity("The boats are in.", "A boat is in.").ShouldBe(1.0);
		Languages
			.English.Similarity("Where is the blacksmith?", "Quantum physics is hard.")
			.ShouldBeLessThan(0.2);
		Languages
			.English.Similarity("red apple pie", "red apple tart")
			.ShouldBe(0.5 * 0.5 + 0.5 * (2.0 / 3.0), 1e-9);
		Languages.English.Similarity("red apple", "apple red").ShouldBe(0.75, 1e-9);
		Languages
			.English.Similarity("The old blacksmith mends swords", "Swords are mended by the smith")
			.ShouldBe(
				Languages.English.Similarity(
					"Swords are mended by the smith",
					"The old blacksmith mends swords"
				),
				1e-12
			);
		Languages.English.Similarity("GRAND WEATHER", "grand weather").ShouldBe(1.0);

		Cases.Each(
			(string a, string b, double expected) =>
				Languages.English.Similarity(a, b).ShouldBe(expected),
			[
				("", "", 1.0),
				("the", "a is", 1.0),
				("", "weather", 0.0),
				("weather", "", 0.0),
				("the", "weather", 0.0),
			]
		);
	}

	[Fact]
	public void ContentWords()
	{
		Cases.Each(
			(string text, string[] expected) =>
				Languages.English.ContentWords(text).ShouldBe(expected),
			[
				("The boats are running quickly", ["boat", "run", "quick"]),
				("Weather's grand today", ["weather", "grand", "today"]),
				("I don't know what you mean", ["know", "mean"]),
				("The AND of", []),
			]
		);

		Cases.Each(
			(string code, string text, string[] expected) =>
				Languages.Get(code).ContentWords(text).ShouldBe(expected),
			[
				("de", "Der Hund läuft", ["der", "hund", "läuft"]),
				("fr", "Le Chat dort", ["le", "chat", "dort"]),
				("ru", "Привет МИР", ["привет", "мир"]),
			]
		);
	}
}
