using Auxil.Randomness;

namespace Auxil.Tests.Randomness;

/// <summary>Tests for the keyed bag set: key independence, changing candidates and saving.</summary>
public sealed class BagSetTests
{
	private static readonly int[] _numbers = [1, 2, 3, 4, 5, 6, 7];

	[Fact]
	public void Next_KeysAreIndependentOfEachOther()
	{
		BagSet<string, int> mixed = new(new Seed(1));
		BagSet<string, int> alone = new(new Seed(1));

		int[] withNoise = [.. Enumerable.Range(0, 30).Select(_ => Interleaved(mixed))];
		int[] withoutNoise = [.. Enumerable.Range(0, 30).Select(_ => alone.Next("a", _numbers))];

		withNoise.ShouldBe(withoutNoise);
	}

	[Fact]
	public void Next_DifferentKeysGiveDifferentSequences()
	{
		BagSet<string, int> set = new(new Seed(1));

		int[] a = [.. Enumerable.Range(0, 21).Select(_ => set.Next("a", _numbers))];
		int[] b = [.. Enumerable.Range(0, 21).Select(_ => set.Next("b", _numbers))];

		a.ShouldNotBe(b);
	}

	[Fact]
	public void Next_RespectsChangingCandidates()
	{
		BagSet<string, int> set = new(new Seed(2));
		set.Next("a", _numbers);

		int[] fewer = [.. Enumerable.Range(0, 100).Select(_ => set.Next("a", [1, 2, 3]))];
		int[] more = [.. Enumerable.Range(0, 100).Select(_ => set.Next("a", [1, 2, 3, 99]))];

		fewer.ShouldAllBe(x => x <= 3);
		more.ShouldContain(99);
	}

	[Fact]
	public void Next_WithAllowed_OnlyReturnsAllowedItems()
	{
		BagSet<string, int> set = new(new Seed(3));

		int[] draws = [.. Enumerable.Range(0, 50).Select(_ => set.Next("a", _numbers, x => x > 5))];

		draws.ShouldAllBe(x => x > 5);
	}

	[Fact]
	public void ContainsForgetAndCount_TrackKeys()
	{
		BagSet<int, int> set = new(new Seed(4));

		set.Next(1, _numbers);
		set.Next(2, _numbers);

		set.Count.ShouldBe(2);
		set.Contains(1).ShouldBeTrue();
		set.Contains(3).ShouldBeFalse();

		set.Forget(1);

		set.Contains(1).ShouldBeFalse();
		set.Count.ShouldBe(1);
	}

	[Fact]
	public void Next_CustomKeyPartChangesTheStream()
	{
		BagSet<string, int> byText = new(new Seed(5));
		BagSet<string, int> custom = new(new Seed(5), key => SeedPart.FromBits((ulong)key.Length));

		int[] a = [.. Enumerable.Range(0, 21).Select(_ => byText.Next("key", _numbers))];
		int[] b = [.. Enumerable.Range(0, 21).Select(_ => custom.Next("key", _numbers))];

		a.ShouldNotBe(b);
	}

	[Fact]
	public void SaveAndLoad_ContinueIdentically()
	{
		BagSet<string, int> set = new(new Seed(6));
		Interleaved(set);
		Interleaved(set);

		BagSetState<string, int> state = set.Save();
		int[] expected = [.. Enumerable.Range(0, 40).Select(_ => Interleaved(set))];
		BagSet<string, int> restored = BagSet<string, int>.Load(state, new Seed(6));

		int[] actual = [.. Enumerable.Range(0, 40).Select(_ => Interleaved(restored))];

		actual.ShouldBe(expected);
	}

	private static int Interleaved(BagSet<string, int> set)
	{
		set.Next("b", _numbers);

		return set.Next("a", _numbers);
	}
}
