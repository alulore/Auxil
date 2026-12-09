using Auxil.Randomness;

namespace Auxil.Tests.Randomness;

/// <summary>Tests for the shuffle bag: rounds, avoiding recent draws, filtered draws and saving.</summary>
public sealed class ShuffleBagTests
{
	[Fact]
	public void Next_DrawsEveryItemExactlyOncePerRound()
	{
		ShuffleBag<int> bag = new(Enumerable.Range(1, 9), new Seed(1).Dice());

		int[] round = Take(bag, 9);

		round.Order().ShouldBe(Enumerable.Range(1, 9));
		bag.Remaining.ShouldBe(0);
	}

	[Fact]
	public void Next_WithTheSameSeed_GivesTheSameSequence()
	{
		ShuffleBag<int> a = new(Enumerable.Range(1, 7), new Seed(2).Dice());
		ShuffleBag<int> b = new(Enumerable.Range(1, 7), new Seed(2).Dice());

		Take(a, 100).ShouldBe(Take(b, 100));
	}

	[Theory]
	[InlineData(2)]
	[InlineData(3)]
	[InlineData(5)]
	[InlineData(9)]
	public void Next_NeverRepeatsBackToBackAcrossRounds(int count)
	{
		ShuffleBag<int> bag = new(Enumerable.Range(1, count), new Seed(3).Dice());

		int[] draws = Take(bag, count * 500);

		draws.Zip(draws.Skip(1)).ShouldAllBe(pair => pair.First != pair.Second);
	}

	[Fact]
	public void Next_NewRoundStartsWithoutTheLastThreeOfTheOldRound()
	{
		ShuffleBag<int> bag = new(Enumerable.Range(1, 9), new Seed(4).Dice());

		int[][] rounds = [.. Take(bag, 9 * 300).Chunk(9)];

		rounds
			.Zip(rounds.Skip(1))
			.ShouldAllBe(pair => !pair.First.TakeLast(3).Intersect(pair.Second.Take(3)).Any());
	}

	[Fact]
	public void Next_AvoidRecentOverrideIsUsed()
	{
		ShuffleBag<int> bag = new(Enumerable.Range(1, 9), new Seed(4).Dice(), avoidRecent: 4);

		int[][] rounds = [.. Take(bag, 9 * 300).Chunk(9)];

		rounds
			.Zip(rounds.Skip(1))
			.ShouldAllBe(pair => !pair.First.TakeLast(4).Intersect(pair.Second.Take(4)).Any());
	}

	[Fact]
	public void NextAllowed_KeepsSkippedItemsForLaterInTheSameRound()
	{
		ShuffleBag<int> bag = new(Enumerable.Range(1, 6), new Seed(5).Dice());

		int[] evens = [bag.Next(IsEven), bag.Next(IsEven), bag.Next(IsEven)];
		int remainingBefore = bag.Remaining;
		int[] rest = Take(bag, 3);

		evens.ShouldAllBe(x => x % 2 == 0);
		remainingBefore.ShouldBe(3);
		rest.Order().ShouldBe([1, 3, 5]);
	}

	[Fact]
	public void NextAllowed_StartsANewRoundWhenNoRemainingItemIsAllowed()
	{
		ShuffleBag<int> bag = new([1, 2, 3], new Seed(6).Dice());

		int first = bag.Next(x => x == 1);
		int second = bag.Next(x => x == 1);

		first.ShouldBe(1);
		second.ShouldBe(1);
		bag.Remaining.ShouldBe(2);
	}

	[Fact]
	public void NextAllowed_WhenNothingIsAllowed_ThrowsAndLeavesTheBagAlone()
	{
		ShuffleBag<int> bag = new([1, 2, 3], new Seed(7).Dice());
		bag.Next();

		Should.Throw<InvalidOperationException>(() => bag.Next(x => x > 10));
		bag.TryNext(x => x > 10, out int item).ShouldBeFalse();
		item.ShouldBe(0);
		bag.Remaining.ShouldBe(2);
	}

	[Fact]
	public void TryNext_ReturnsTheAllowedItem()
	{
		ShuffleBag<int> bag = new([1, 2, 3], new Seed(7).Dice());

		bag.TryNext(x => x == 2, out int item).ShouldBeTrue();
		item.ShouldBe(2);
	}

	[Fact]
	public void Add_MidRound_JoinsTheRestOfTheRound()
	{
		ShuffleBag<int> bag = new([1, 2, 3, 4], new Seed(8).Dice());
		bag.Next();

		bag.Add(5);

		bag.Count.ShouldBe(5);
		bag.Remaining.ShouldBe(4);
		bag.Items.ShouldContain(5);
		Take(bag, 4).ShouldContain(5);
	}

	[Fact]
	public void Add_Duplicate_Throws()
	{
		ShuffleBag<int> bag = new([1, 2], new Seed(8).Dice());

		Should.Throw<ArgumentException>(() => bag.Add(2));
	}

	[Fact]
	public void Remove_MidRound_NeverReturnsTheItemAgain()
	{
		ShuffleBag<int> bag = new([1, 2, 3, 4], new Seed(9).Dice());
		bag.Next();

		bag.Remove(2).ShouldBeTrue();
		bag.Remove(2).ShouldBeFalse();

		bag.Count.ShouldBe(3);
		Take(bag, 300).ShouldNotContain(2);
	}

	[Fact]
	public void Constructor_WithDuplicates_Throws() =>
		Should.Throw<ArgumentException>(() => new ShuffleBag<int>([1, 2, 1], new Seed(1).Dice()));

	[Fact]
	public void Constructor_UsesTheGivenComparerForDuplicates() =>
		Should.Throw<ArgumentException>(() =>
			new ShuffleBag<string>(
				["a", "A"],
				new Seed(1).Dice(),
				comparer: StringComparer.OrdinalIgnoreCase
			)
		);

	[Fact]
	public void Next_WithASingleItem_AlwaysReturnsIt()
	{
		ShuffleBag<string> bag = new(["only"], new Seed(10).Dice());

		Enumerable.Range(0, 20).Select(_ => bag.Next()).ShouldAllBe(x => x == "only");
	}

	[Fact]
	public void Next_OnAnEmptyBag_Throws()
	{
		ShuffleBag<int> bag = new([], new Seed(10).Dice());

		Should.Throw<InvalidOperationException>(() => bag.Next());
	}

	[Fact]
	public void SaveAndLoad_ContinueIdentically()
	{
		Dice dice = new Seed(11).Dice();
		ShuffleBag<int> bag = new(Enumerable.Range(1, 7), dice);
		Take(bag, 11);

		ShuffleBagState<int> state = bag.Save();
		DiceState diceState = dice.Save();
		int[] expected = Take(bag, 40);
		ShuffleBag<int> restored = ShuffleBag<int>.Load(state, Dice.Load(diceState));

		Take(restored, 40).ShouldBe(expected);
	}

	private static bool IsEven(int value) => value % 2 == 0;

	private static int[] Take(ShuffleBag<int> bag, int count) =>
		[.. Enumerable.Range(0, count).Select(_ => bag.Next())];
}
