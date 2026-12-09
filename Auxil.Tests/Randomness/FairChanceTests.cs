using Auxil.Randomness;

namespace Auxil.Tests.Randomness;

/// <summary>Tests for the fair chance: long-run rate, bounded streaks and saving.</summary>
public sealed class FairChanceTests
{
	[Theory]
	[InlineData(0.1)]
	[InlineData(0.25)]
	[InlineData(0.5)]
	public void Roll_LongRunRateMatchesTheRequestedChance(double chance)
	{
		FairChance fair = new(chance, new Seed(1).Dice());

		int hits = Rolls(fair, 200_000).Count(hit => hit);

		(hits / 200_000.0).ShouldBe(chance, 0.01);
	}

	[Theory]
	[InlineData(0.1)]
	[InlineData(0.25)]
	[InlineData(0.5)]
	public void Roll_NeverLosesLongerThanMaxMisses(double chance)
	{
		FairChance fair = new(chance, new Seed(2).Dice());

		int longestStreak = LongestLosingStreak(Rolls(fair, 200_000));

		longestStreak.ShouldBeLessThanOrEqualTo(fair.MaxMisses);
	}

	[Fact]
	public void CurrentChance_RisesAfterAMissAndResetsAfterAHit()
	{
		FairChance fair = new(0.25, new Seed(3).Dice());
		double start = fair.CurrentChance;

		RollUntil(fair, false);
		double afterMiss = fair.CurrentChance;
		RollUntil(fair, true);

		afterMiss.ShouldBeGreaterThan(start);
		fair.CurrentChance.ShouldBe(start);
		fair.Misses.ShouldBe(0);
	}

	[Fact]
	public void Roll_WithTheSameSeed_GivesTheSameResults()
	{
		FairChance a = new(0.3, new Seed(4).Dice());
		FairChance b = new(0.3, new Seed(4).Dice());

		Rolls(a, 500).ShouldBe(Rolls(b, 500));
	}

	[Theory]
	[InlineData(0.25, 0.0847)]
	[InlineData(0.1, 0.01475)]
	[InlineData(0.5, 0.3021)]
	public void FirstChance_MatchesTheKnownConstants(double chance, double constant)
	{
		FairChance fair = new(chance, new Seed(5).Dice());

		fair.CurrentChance.ShouldBe(constant, 0.001);
		fair.Chance.ShouldBe(chance);
	}

	[Fact]
	public void Chance_OfOne_AlwaysHits()
	{
		FairChance fair = new(1, new Seed(6).Dice());

		Rolls(fair, 1_000).ShouldAllBe(hit => hit);
		fair.MaxMisses.ShouldBe(0);
	}

	[Theory]
	[InlineData(0.0)]
	[InlineData(0.0009)]
	[InlineData(-0.5)]
	[InlineData(1.5)]
	[InlineData(double.NaN)]
	public void Constructor_WithInvalidChance_Throws(double chance) =>
		Should.Throw<ArgumentOutOfRangeException>(() => new FairChance(chance, new Seed(1).Dice()));

	[Fact]
	public void Constructor_WithMinChance_Works()
	{
		FairChance fair = new(FairChance.MIN_CHANCE, new Seed(1).Dice());

		fair.MaxMisses.ShouldBeGreaterThan(0);
	}

	[Fact]
	public void SaveRestoreAndReset_HandleTheMisses()
	{
		Dice dice = new Seed(7).Dice();
		FairChance fair = new(0.1, dice);
		Rolls(fair, 3);
		FairChanceState state = fair.Save();
		double chanceThen = fair.CurrentChance;

		fair.Reset();
		fair.Misses.ShouldBe(0);
		fair.Restore(state);

		fair.Misses.ShouldBe(state.Misses);
		fair.CurrentChance.ShouldBe(chanceThen);
		Should.Throw<ArgumentOutOfRangeException>(() =>
			fair.Restore(new FairChanceState(fair.MaxMisses + 1))
		);
	}

	private static void RollUntil(FairChance fair, bool wanted)
	{
		while (fair.Roll() != wanted)
		{
			fair.Misses.ShouldBeLessThanOrEqualTo(fair.MaxMisses);
		}
	}

	private static bool[] Rolls(FairChance fair, int count) =>
		[.. Enumerable.Range(0, count).Select(_ => fair.Roll())];

	private static int LongestLosingStreak(bool[] rolls) =>
		rolls
			.Aggregate((Current: 0, Longest: 0), (streak, hit) =>
				hit
					? (0, streak.Longest)
					: (streak.Current + 1, Math.Max(streak.Longest, streak.Current + 1))
			)
			.Longest;
}
