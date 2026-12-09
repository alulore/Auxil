using Auxil.Randomness;

namespace Auxil.Utilities.DummyUtility;

/// <summary>Generates dummy text such as lorem ipsum and English gibberish.</summary>
[PublicAPI]
public static class Dummy
{
	/// <summary>Returns a random word from the given data set.</summary>
	/// <param name="type">The word set to draw from.</param>
	/// <param name="dice">The dice to roll with. Null uses fresh unseeded dice.</param>
	public static string Word(DummyDataType type, Dice? dice = null)
	{
		dice ??= Seed.Fresh().Dice();

		return type switch
		{
			DummyDataType.LoremIpsum => dice.Pick(StaticDummyData.LoremWords),
			DummyDataType.EnglishGibberish => dice.Pick(StaticDummyData.RandomEnglishWords),
			_ => throw new ArgumentException($"{type} is not a valid DummyDataType.", nameof(type)),
		};
	}

	/// <summary>Returns the requested number of random words.</summary>
	/// <param name="type">The word set to draw from.</param>
	/// <param name="count">The number of words to produce.</param>
	/// <param name="dice">The dice to roll with. Null uses fresh unseeded dice.</param>
	public static List<string> Words(DummyDataType type, int count = 3, Dice? dice = null)
	{
		dice ??= Seed.Fresh().Dice();

		return Enumerable.Range(1, count).Select(_ => Word(type, dice)).ToList();
	}

	/// <summary>Returns a capitalized sentence ending with a period.</summary>
	/// <param name="type">The word set to draw from.</param>
	/// <param name="minWordCount">The minimum number of words, inclusive.</param>
	/// <param name="maxWordCount">The maximum number of words, inclusive.</param>
	/// <param name="dice">The dice to roll with. Null uses fresh unseeded dice.</param>
	public static string Sentence(
		DummyDataType type,
		int minWordCount = 5,
		int maxWordCount = 12,
		Dice? dice = null
	)
	{
		dice ??= Seed.Fresh().Dice();

		int numberOfWords = NextInclusive(minWordCount, maxWordCount, dice);
		string sentence = string.Join(" ", Words(type, numberOfWords, dice));

		return sentence.Capitalize().Suffix(".");
	}

	/// <summary>Returns the requested number of sentences joined by a separator.</summary>
	/// <param name="type">The word set to draw from.</param>
	/// <param name="count">The number of sentences to produce.</param>
	/// <param name="separator">The separator between sentences.</param>
	/// <param name="dice">The dice to roll with. Null uses fresh unseeded dice.</param>
	public static string Sentences(
		DummyDataType type,
		int count = 3,
		string separator = "\n",
		Dice? dice = null
	)
	{
		dice ??= Seed.Fresh().Dice();

		IEnumerable<string> sentences = Enumerable
			.Range(1, count)
			.Select(_ => Sentence(type, dice: dice));

		return string.Join(separator, sentences);
	}

	/// <summary>Returns a paragraph made of the requested number of sentences.</summary>
	/// <param name="type">The word set to draw from.</param>
	/// <param name="minSentenceCount">The minimum number of sentences, inclusive.</param>
	/// <param name="maxSentenceCount">The maximum number of sentences, inclusive.</param>
	/// <param name="dice">The dice to roll with. Null uses fresh unseeded dice.</param>
	public static string Paragraph(
		DummyDataType type,
		int minSentenceCount = 3,
		int maxSentenceCount = 7,
		Dice? dice = null
	)
	{
		dice ??= Seed.Fresh().Dice();

		return Sentences(type, NextInclusive(minSentenceCount, maxSentenceCount, dice), dice: dice);
	}

	/// <summary>Returns the requested number of paragraphs joined by a separator.</summary>
	/// <param name="type">The word set to draw from.</param>
	/// <param name="count">The number of paragraphs to produce.</param>
	/// <param name="separator">The separator between paragraphs.</param>
	/// <param name="dice">The dice to roll with. Null uses fresh unseeded dice.</param>
	public static string Paragraphs(
		DummyDataType type,
		int count = 3,
		string separator = "\n\n",
		Dice? dice = null
	)
	{
		dice ??= Seed.Fresh().Dice();

		IEnumerable<string> paragraphs = Enumerable
			.Range(1, count)
			.Select(_ => Paragraph(type, dice: dice));

		return string.Join(separator, paragraphs);
	}

	private static int NextInclusive(int minimum, int maximum, Dice dice)
	{
		int exclusiveMaximum = maximum + 1;
		ArgumentOutOfRangeException.ThrowIfGreaterThan(minimum, exclusiveMaximum);

		return minimum == exclusiveMaximum ? minimum : dice.Range(minimum, exclusiveMaximum);
	}
}
