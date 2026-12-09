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

	[Fact]
	public void LongestLength_HandlesTwentyThousandCharacters() =>
		Subsequences
			.LongestLength(new string('a', 20_000), new string('a', 20_000) + "b")
			.ShouldBe(20_000);

	[Fact]
	public void Longest_HandlesLongInputsWithoutLargeTables()
	{
		string first = new('a', 6_000);
		string second = new string('a', 3_000) + new string('b', 3_000);

		Subsequences.Longest(first, second).ShouldBe(new string('a', 3_000));
	}
}
