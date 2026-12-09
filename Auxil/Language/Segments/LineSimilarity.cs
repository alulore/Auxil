namespace Auxil.Language.Segments;

/// <summary>
/// How alike two texts are, from 0 to 1: half the Jaccard index of their content-word sets plus half the longest
/// common subsequence of their content-word sequences divided by the longer sequence. Two texts without content
/// words are the same (1) and one without is different from one with (0).
/// </summary>
internal static class LineSimilarity
{
	/// <summary>The similarity of two texts.</summary>
	/// <param name="language">The language that finds the content words.</param>
	/// <param name="first">The first text.</param>
	/// <param name="second">The second text.</param>
	internal static double Of(LanguageBase language, string first, string second)
	{
		List<string> left = ContentWordList.Of(language, first);
		List<string> right = ContentWordList.Of(language, second);

		if (left.Count == 0 || right.Count == 0)
		{
			return left.Count == right.Count ? 1.0 : 0.0;
		}

		return (0.5 * Jaccard(left, right))
			+ (0.5 * CommonSubsequence(left, right) / Math.Max(left.Count, right.Count));
	}

	private static double Jaccard(List<string> left, List<string> right)
	{
		HashSet<string> union = new(left, StringComparer.Ordinal);
		HashSet<string> common = new(left, StringComparer.Ordinal);
		common.IntersectWith(right);
		union.UnionWith(right);
		return (double)common.Count / union.Count;
	}

	private static int CommonSubsequence(List<string> left, List<string> right)
	{
		int[] previous = new int[right.Count + 1];
		int[] current = new int[right.Count + 1];

		foreach (string a in left)
		{
			for (int j = 1; j <= right.Count; j++)
			{
				current[j] =
					a == right[j - 1] ? previous[j - 1] + 1 : Math.Max(previous[j], current[j - 1]);
			}

			(previous, current) = (current, previous);
		}

		return previous[right.Count];
	}
}
