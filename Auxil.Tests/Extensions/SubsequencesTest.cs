using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(Subsequences))]
public sealed class SubsequencesTest
{
	private static string RandomText(Random random, int length, string alphabet) =>
		new(
			Enumerable
				.Range(0, length)
				.Select(_ => alphabet[random.Next(alphabet.Length)])
				.ToArray()
		);

	private static bool IsSubsequence(string sub, string text)
	{
		int next = 0;

		foreach (char c in text)
		{
			if (next < sub.Length && sub[next] == c)
			{
				next++;
			}
		}

		return next == sub.Length;
	}

	/// <summary>Plain full-table dynamic programme: obviously right, and only used on short texts.</summary>
	private static int ReferenceLength(string first, string second)
	{
		int[,] table = new int[first.Length + 1, second.Length + 1];

		for (int i = 1; i <= first.Length; i++)
		{
			for (int j = 1; j <= second.Length; j++)
			{
				table[i, j] =
					first[i - 1] == second[j - 1]
						? table[i - 1, j - 1] + 1
						: Math.Max(table[i - 1, j], table[i, j - 1]);
			}
		}

		return table[first.Length, second.Length];
	}

	private static bool RandomPairsAgree()
	{
		Random random = new(7);

		for (int i = 0; i < 200; i++)
		{
			string first = RandomText(random, random.Next(0, 40), "abc");
			string second = RandomText(random, random.Next(0, 40), "abc");
			string longest = Subsequences.Longest(first, second);

			bool agrees =
				longest.Length == Subsequences.LongestLength(first, second)
				&& longest.Length == ReferenceLength(first, second)
				&& Subsequences.LongestLength(first, second)
					== Subsequences.LongestLength(second, first)
				&& IsSubsequence(longest, first)
				&& IsSubsequence(longest, second);

			if (!agrees)
			{
				return false;
			}
		}

		return true;
	}

	[Fact]
	public void Longest()
	{
		RandomPairsAgree().ShouldBeTrue();

		string first = new('a', 1_500);
		string second = new string('a', 750) + new string('b', 750);

		Subsequences.Longest(first, second).ShouldBe(new string('a', 750));
	}

	[Fact]
	public void LongestLength()
	{
		Cases.Each(
			(string first, string second, int expected) =>
				Subsequences.LongestLength(first, second).ShouldBe(expected),
			[
				("AGGTAB", "GXTXAYB", 4),
				("", "abc", 0),
				("abc", "", 0),
				("abc", "xyz", 0),
				("\U0001F642\U0001F642", "\U0001F643\U0001F642", 1),
				("\U0001F642", "\U0001F643", 0),
				("é", "e", 0),
				("éé", "é", 1),
			]
		);

		string first2 = new('a', 4_000);
		string second2 = new string('a', 4_000) + "b";

		long before = GC.GetAllocatedBytesForCurrentThread();
		int length = Subsequences.LongestLength(first2, second2);
		long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

		length.ShouldBe(4_000);
		allocated.ShouldBeLessThan(1_000_000);
	}
}
