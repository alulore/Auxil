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
	public void Longest_IsACommonSubsequenceAndMatchesLength() => RandomPairsAgree().ShouldBeTrue();

	[Theory]
	[InlineData("AGGTAB", "GXTXAYB", 4)]
	[InlineData("", "abc", 0)]
	[InlineData("abc", "", 0)]
	[InlineData("abc", "xyz", 0)]
	[InlineData("\U0001F642\U0001F642", "\U0001F643\U0001F642", 1)]
	[InlineData("\U0001F642", "\U0001F643", 0)]
	[InlineData("é", "e", 0)]
	[InlineData("éé", "é", 1)]
	public void LongestLength(string first, string second, int expected) =>
		Subsequences.LongestLength(first, second).ShouldBe(expected);

	/// <summary>
	/// A full table for these texts would take 4,000 x 4,001 ints, 64 MB; the two-row version needs well under 1 MB.
	/// </summary>
	[Fact]
	public void LongestLength_HandlesLongTextsInTwoRowsOfMemory()
	{
		string first = new('a', 4_000);
		string second = new string('a', 4_000) + "b";

		long before = GC.GetAllocatedBytesForCurrentThread();
		int length = Subsequences.LongestLength(first, second);
		long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

		length.ShouldBe(4_000);
		allocated.ShouldBeLessThan(1_000_000);
	}

	[Fact]
	public void Longest_HandlesLongInputs()
	{
		string first = new('a', 1_500);
		string second = new string('a', 750) + new string('b', 750);

		Subsequences.Longest(first, second).ShouldBe(new string('a', 750));
	}
}
