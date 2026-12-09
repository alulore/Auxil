using Auxil.Language.Segments;
using Auxil.Tests.Language.Generated;

namespace Auxil.Tests.Language;

/// <summary>Runs the official Unicode break tests against the untailored engines.</summary>
internal static class SegmentConformance
{
	public static SegmentReport Words() => Run(WordBreakVectors.All, WordBoundaries);

	public static SegmentReport Sentences() => Run(SentenceBreakVectors.All, SentenceBoundaries);

	private static SegmentReport Run(SegmentVector[] vectors, Func<string, int[]> split)
	{
		List<string> failures = [];

		foreach (SegmentVector vector in vectors)
		{
			int[] actual = split(vector.Text);

			if (!actual.SequenceEqual(vector.Boundaries))
			{
				failures.Add(
					$"line {vector.Line}: expected [{string.Join(", ", vector.Boundaries)}] got [{string.Join(", ", actual)}]"
				);
			}
		}

		return new SegmentReport(vectors.Length, failures);
	}

	private static int[] WordBoundaries(string text)
	{
		List<int> boundaries = [0];
		WordBreakEnumerator words = new(text);

		while (words.MoveNext())
		{
			boundaries.Add(words.End);
		}

		return [.. boundaries];
	}

	private static int[] SentenceBoundaries(string text)
	{
		List<int> boundaries = [0];
		SentenceBreakEnumerator sentences = new(text);

		while (sentences.MoveNext())
		{
			boundaries.Add(sentences.End);
		}

		return [.. boundaries];
	}
}
