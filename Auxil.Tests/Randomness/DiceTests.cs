using Auxil.Randomness;

namespace Auxil.Tests.Randomness;

/// <summary>Tests for dice: ranges, chance, bell curve, picking, shuffling and saving.</summary>
public sealed class DiceTests
{
	private const int SAMPLES = 50_000;

	[Fact]
	public void Range()
	{
		Dice dice = new Seed(1).Dice();

		int[] rolls = Draw(60_000, () => dice.Range(1, 7));

		rolls.ShouldAllBe(r => r >= 1 && r <= 6);
		Enumerable
			.Range(1, 6)
			.ShouldAllBe(face => Math.Abs(rolls.Count(r => r == face) - 10_000) <= 500);

		Dice dice2 = new Seed(1).Dice();

		Draw(50, () => dice2.Range(5, 6)).ShouldAllBe(r => r == 5);
		Draw(50, () => dice2.Range(5L, 6L)).ShouldAllBe(r => r == 5L);

		Dice dice3 = new Seed(1).Dice();

		Should.Throw<ArgumentOutOfRangeException>(() => dice3.Range(5, 5));
		Should.Throw<ArgumentOutOfRangeException>(() => dice3.Range(6, 5));
		Should.Throw<ArgumentOutOfRangeException>(() => dice3.Range(6L, 5L));
	}

	[Fact]
	public void Range_BadFractionalRangeThrows()
	{
		Dice dice = new Seed(1).Dice();

		Should.Throw<ArgumentOutOfRangeException>(() => dice.Range(1.0, 1.0));
		Should.Throw<ArgumentOutOfRangeException>(() => dice.Range(0.0, double.PositiveInfinity));
		Should.Throw<ArgumentOutOfRangeException>(() => dice.Range(double.NaN, 1.0));
		Should.Throw<ArgumentOutOfRangeException>(() => dice.Range(0f, float.NaN));

		Dice dice2 = new Seed(2).Dice();

		long[] values = Draw(1_000, () => dice2.Range(long.MinValue, long.MaxValue));

		values.ShouldContain(v => v < 0);
		values.ShouldContain(v => v > 0);
		dice2.Range(int.MinValue, int.MaxValue).ShouldBeInRange(int.MinValue, int.MaxValue - 1);
	}

	[Fact]
	public void DoubleAndFloat_StayInUnitInterval()
	{
		Dice dice = new Seed(3).Dice();

		Draw(100_000, dice.Double).ShouldAllBe(d => d >= 0.0 && d < 1.0);
		Draw(100_000, dice.Float).ShouldAllBe(f => f >= 0f && f < 1f);
	}

	[Fact]
	public void RangeFractional_StaysBelowMax()
	{
		Dice dice = new Seed(4).Dice();

		Draw(20_000, () => dice.Range(-3.0, 3.0)).ShouldAllBe(d => d >= -3.0 && d < 3.0);
		Draw(20_000, () => dice.Range(-3f, 3f)).ShouldAllBe(f => f >= -3f && f < 3f);
	}

	[Fact]
	public void Chance()
	{
		Dice dice = new Seed(5).Dice();

		Draw(1_000, () => dice.Chance(0)).ShouldAllBe(hit => !hit);
		Draw(1_000, () => dice.Chance(1)).ShouldAllBe(hit => hit);

		Dice dice2 = new Seed(5).Dice();

		Should.Throw<ArgumentOutOfRangeException>(() => dice2.Chance(-0.1));
		Should.Throw<ArgumentOutOfRangeException>(() => dice2.Chance(1.1));
		Should.Throw<ArgumentOutOfRangeException>(() => dice2.Chance(double.NaN));
	}

	[Fact]
	public void Bell()
	{
		Dice dice = new Seed(6).Dice();

		(double mean, double deviation, double maxAbs) = Measure(
			Draw(SAMPLES, () => dice.Bell(0.0, 1.0))
		);

		mean.ShouldBe(0.0, 0.02);
		deviation.ShouldBe(1.0, 0.05);
		maxAbs.ShouldBeLessThanOrEqualTo(6.0);

		Dice dice2 = new Seed(8).Dice();

		dice2.Bell(12.5, 0).ShouldBe(12.5);
		dice2.Bell(12.5f, 0f).ShouldBe(12.5f);

		Dice dice3 = new Seed(8).Dice();

		Should.Throw<ArgumentOutOfRangeException>(() => dice3.Bell(0, -1));
		Should.Throw<ArgumentOutOfRangeException>(() => dice3.Bell(0, double.NaN));
		Should.Throw<ArgumentOutOfRangeException>(() => dice3.Bell(0f, float.PositiveInfinity));
	}

	[Fact]
	public void BellFloat_HasMeanAndSpreadAndIsBounded()
	{
		Dice dice = new Seed(7).Dice();

		(double mean, double deviation, double maxAbs) = Measure(
			Draw(SAMPLES, () => (double)dice.Bell(0f, 1f))
		);

		mean.ShouldBe(0.0, 0.02);
		deviation.ShouldBe(1.0, 0.05);
		maxAbs.ShouldBeLessThanOrEqualTo(6.0);
	}

	[Fact]
	public void SaveAndLoad_ContinueTheSameSequence()
	{
		Dice dice = new Seed(9).Dice();
		Draw(3, dice.Bits);

		DiceState state = dice.Save();
		ulong[] expected = Draw(10, dice.Bits);
		Dice restored = Dice.Load(state);

		state.Position.ShouldBe(3UL);
		restored.Seed.ShouldBe(dice.Seed);
		Draw(10, restored.Bits).ShouldBe(expected);
	}

	[Fact]
	public void Position_SetRewinds()
	{
		Dice dice = new Seed(10).Dice();
		ulong first = dice.Bits();
		ulong second = dice.Bits();

		dice.Position.ShouldBe(2UL);
		dice.Position = 0;

		dice.Bits().ShouldBe(first);
		dice.Bits().ShouldBe(second);
	}

	[Fact]
	public void Weighted()
	{
		Dice dice = new Seed(11).Dice();
		string[] items = ["zero", "common", "rare", "zero2"];

		Draw(10_000, () => dice.Weighted(items, Weight))
			.ShouldAllBe(item => item == "common" || item == "rare");

		Dice dice2 = new Seed(12).Dice();
		string[] items2 = ["zero", "common", "rare", "zero2"];

		string[] picks = Draw(10_000, () => dice2.Weighted(items2, Weight));

		(picks.Count(item => item == "common") / 10_000.0).ShouldBe(0.75, 0.02);

		Dice dice3 = new Seed(12).Dice();
		int[] items3 = [1, 2];

		Should.Throw<ArgumentException>(() => dice3.Weighted(items3, _ => 0));
		Should.Throw<ArgumentException>(() => dice3.Weighted(items3, i => i == 1 ? -1 : 2));
		Should.Throw<ArgumentException>(() => dice3.Weighted(items3, _ => double.NaN));
		Should.Throw<ArgumentException>(() => dice3.Weighted(items3, _ => double.PositiveInfinity));
		Should.Throw<ArgumentException>(() => dice3.Weighted(Array.Empty<int>(), _ => 1));
	}

	[Fact]
	public void Shuffle()
	{
		List<int> original = [.. Enumerable.Range(0, 50)];
		List<int> a = [.. original];
		List<int> b = [.. original];

		new Seed(13).Dice().Shuffle(a);
		new Seed(13).Dice().Shuffle(b);

		a.Order().ShouldBe(original);
		a.ShouldBe(b);
		a.ShouldNotBe(original);

		List<int> a2 = [.. Enumerable.Range(0, 50)];
		List<int> other = [.. a2];

		new Seed(13).Dice().Shuffle(a2);
		new Seed(14).Dice().Shuffle(other);

		a2.ShouldNotBe(other);

		List<int> list = [.. Enumerable.Range(0, 50)];
		int[] array = [.. list];

		new Seed(13).Dice().Shuffle(list);
		new Seed(13).Dice().Shuffle(array.AsSpan());

		array.ShouldBe(list);
	}

	[Fact]
	public void Pick()
	{
		Dice dice = new Seed(15).Dice();
		string[] items = ["a", "b", "c"];

		string[] fromList = Draw(200, () => dice.Pick((IReadOnlyList<string>)items));
		string[] fromSpan = Draw(200, () => dice.Pick(items.AsSpan()));

		fromList.ShouldAllBe(item => items.Contains(item));
		fromSpan.ShouldAllBe(item => items.Contains(item));
		fromList.Distinct().Count().ShouldBe(3);

		Dice dice2 = new Seed(15).Dice();

		Should.Throw<ArgumentException>(() => dice2.Pick(new List<int>()));
		Should.Throw<ArgumentException>(() => dice2.Pick(ReadOnlySpan<int>.Empty));
	}

	[Fact]
	public void AsRandom()
	{
		Random random = new Seed(16).Dice().AsRandom();

		Draw(1_000, () => random.Next(10)).ShouldAllBe(v => v >= 0 && v < 10);
		Draw(1_000, () => random.Next(-5, 5)).ShouldAllBe(v => v >= -5 && v < 5);
		Draw(1_000, random.Next).ShouldAllBe(v => v >= 0 && v < int.MaxValue);
		Draw(1_000, () => random.NextInt64(100)).ShouldAllBe(v => v >= 0 && v < 100);
		Draw(1_000, random.NextDouble).ShouldAllBe(v => v >= 0 && v < 1);

		Dice dice = new Seed(16).Dice();
		Random random2 = dice.AsRandom();

		int first = random2.Next(1000);

		first.ShouldBe(new Seed(16).Dice().Range(0, 1000));
		dice.Position.ShouldBeGreaterThan(0UL);

		ulong before = dice.Position;
		random2.NextBytes(new byte[9]);
		dice.Position.ShouldBe(before + 2);
	}

	private static double Weight(string item) =>
		item switch
		{
			"common" => 3,
			"rare" => 1,
			_ => 0,
		};

	private static T[] Draw<T>(int count, Func<T> roll) =>
		[.. Enumerable.Range(0, count).Select(_ => roll())];

	private static (double Mean, double Deviation, double MaxAbs) Measure(double[] values)
	{
		double mean = values.Average();
		double deviation = Math.Sqrt(values.Sum(v => (v - mean) * (v - mean)) / values.Length);

		return (mean, deviation, values.Max(Math.Abs));
	}
}
