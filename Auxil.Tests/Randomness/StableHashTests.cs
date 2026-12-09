using Auxil.Randomness;

namespace Auxil.Tests.Randomness;

/// <summary>Tests for stable hashing: pinned values, keying rules, unit values, picking and short ids.</summary>
public sealed class StableHashTests
{
	[Fact]
	public void GoldenValues_BreakEverySavedWorldIfChanged()
	{
		StableHash.Of("Maren").ShouldBe(9056709099791345978UL);
		StableHash.Of(42).ShouldBe(7760072293395518107UL);
		StableHash.Of(7UL, "Maren", "mood", 12).ShouldBe(16031826998986848212UL);
		StableHash.Combine(1UL, 2UL).ShouldBe(3209279177834883575UL);
		StableHash.ToUnit(StableHash.Of("Maren")).ShouldBe(0.4909651840781507);
		StableHash.ToShortId(StableHash.Of("Maren")).ShouldBe("fpqy9w");
		StableHash.ToShortId(ulong.MaxValue, 13).ShouldBe("zzzzzzzzzzzzy");
	}

	[Fact]
	public void Of_MatchesSeedFromAndAt()
	{
		Seed seed = Seed.From("world");

		StableHash.Of("world").ShouldBe(seed.Value);
		StableHash
			.Of(seed.Value, "Maren", "storm", 12)
			.ShouldBe(seed.At("Maren", "storm", 12).Value);
		StableHash.Of(seed.Value, "a", "b").ShouldBe(seed.At("a", "b").Value);
		StableHash.Of(seed.Value, "a").ShouldBe(seed.At("a").Value);
	}

	[Fact]
	public void Of_MultipleTexts_EqualsCombiningTheirHashes()
	{
		StableHash
			.Of("a", "b", "c")
			.ShouldBe(
				StableHash.Combine(
					StableHash.Combine(StableHash.Of("a"), StableHash.Of("b")),
					StableHash.Of("c")
				)
			);
		StableHash
			.Of("a", "b")
			.ShouldBe(StableHash.Combine(StableHash.Of("a"), StableHash.Of("b")));
	}

	[Fact]
	public void Of_OrderMatters()
	{
		StableHash.Of("a", "b").ShouldNotBe(StableHash.Of("b", "a"));
		StableHash.Combine(1UL, 2UL).ShouldNotBe(StableHash.Combine(2UL, 1UL));
		StableHash.Of(7UL, "x", 2).ShouldNotBe(StableHash.Of(7UL, "2", 0));
	}

	[Fact]
	public void Of_TextBoundariesAreKept()
	{
		StableHash.Of("ab", "c").ShouldNotBe(StableHash.Of("a", "bc"));
		StableHash.Of("12").ShouldNotBe(StableHash.Of(12));
	}

	[Theory]
	[InlineData(0UL, 0.0)]
	[InlineData(ulong.MaxValue, 0.99999999999999989)]
	[InlineData(1UL << 63, 0.5)]
	public void ToUnit_UsesTheTopBits(ulong hash, double expected) =>
		StableHash.ToUnit(hash).ShouldBe(expected);

	[Fact]
	public void ToUnit_NeverReachesOne() =>
		HashesOf(5000).ShouldAllBe(h => StableHash.ToUnit(h) >= 0.0 && StableHash.ToUnit(h) < 1.0);

	[Fact]
	public void Pick_IsDeterministicAndCoversEveryItem()
	{
		string[] items = ["a", "b", "c", "d", "e"];

		StableHash.Pick(items, 99UL).ShouldBe(StableHash.Pick(items, 99UL));
		HashesOf(500).Select(h => StableHash.Pick(items, h)).Distinct().Order().ShouldBe(items);
	}

	[Fact]
	public void Pick_IsUnbiased()
	{
		int[] items = [0, 1, 2];

		int[] counts = Counts(HashesOf(30000).Select(h => StableHash.Pick(items, h)), 3);

		counts.ShouldAllBe(c => c > 9600 && c < 10400);
	}

	[Fact]
	public void Pick_ByKey_UsesTheHashOfTheKey()
	{
		string[] items = ["a", "b", "c", "d", "e", "f", "g"];

		StableHash.Pick(items, "Maren").ShouldBe(StableHash.Pick(items, StableHash.Of("Maren")));
		StableHash.Pick(items, "Maren").ShouldBe("b");
	}

	[Fact]
	public void Pick_FromNothing_Throws() =>
		Should.Throw<ArgumentException>(() => StableHash.Pick(Array.Empty<int>(), 1UL));

	[Fact]
	public void ToShortId_UsesTheUnambiguousAlphabetFromTheTopBits()
	{
		string all = string.Concat(
			Enumerable.Range(0, 32).Select(i => StableHash.ToShortId((ulong)i << 59, 1))
		);

		all.ShouldBe("0123456789abcdefghjkmnpqrstvwxyz");
		all.IndexOfAny(['i', 'l', 'o', 'u']).ShouldBe(-1);
		StableHash.ToShortId(0xFFC0UL << 48, 2).ShouldBe("zz");
	}

	[Fact]
	public void ToShortId_IsAPrefixOfLongerIds()
	{
		ulong hash = StableHash.Of("Bram");

		StableHash.ToShortId(hash, 13).ShouldStartWith(StableHash.ToShortId(hash, 6));
		StableHash.ToShortId(hash).Length.ShouldBe(6);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(14)]
	[InlineData(-1)]
	public void ToShortId_LengthOutsideOneToThirteen_Throws(int length) =>
		Should.Throw<ArgumentOutOfRangeException>(() => StableHash.ToShortId(1UL, length));

	[Fact]
	public void ToShortId_HasFewCollisions() =>
		HashesOf(2000).Select(h => StableHash.ToShortId(h, 8)).Distinct().Count().ShouldBe(2000);

	private static ulong[] HashesOf(int count) =>
		[.. Enumerable.Range(0, count).Select(i => StableHash.Of(5UL, "key", i))];

	private static int[] Counts(IEnumerable<int> values, int size)
	{
		int[] counts = new int[size];

		foreach (int value in values)
		{
			counts[value]++;
		}

		return counts;
	}
}
