using Auxil.Procedural;
using Auxil.Randomness;

namespace Auxil.Tests.Procedural;

/// <summary>Tests for gradient and simplex noise: golden values, range, smoothness and variety.</summary>
public sealed class NoiseTests
{
	private const double SMOOTH_STEP = 1e-4;
	private const double SMOOTH_LIMIT = 1e-2;

	private readonly Noise _noise = new(new Seed(42));

	[Fact]
	public void GoldenValues_BreakSavedWorldsIfChanged()
	{
		_noise.At(0.37).ShouldBe(-0.19401626422208268);
		_noise.At(0.37, 1.91).ShouldBe(0.6857632700977282);
		_noise.At(0.37, 1.91, -2.53).ShouldBe(0.4612626757974649);
		_noise.Layered(3.3, 4.4).ShouldBe(-0.16493548362997767);
		_noise.Ridged(3.3, 4.4).ShouldBe(0.2463189571142372);
		_noise.Turbulence(3.3, 4.4).ShouldBe(0.42749424631136523);
		_noise.Warped(3.3, 4.4, 2.0).ShouldBe(-0.5140993366886832);
		_noise.Loop(1.3, 8).ShouldBe(-0.12197018662203851);
		_noise.Tiled(1.3, 2.9, 8, 8).ShouldBe(0.38952557763940343);
	}

	[Fact]
	public void At1D_StaysInRange() =>
		NoiseSamples.Sample((x, _, _) => _noise.At(x)).ShouldAllBe(v => v >= -1 && v <= 1);

	[Fact]
	public void At2D_StaysInRange() =>
		NoiseSamples.Sample((x, y, _) => _noise.At(x, y)).ShouldAllBe(v => v >= -1 && v <= 1);

	[Fact]
	public void At3D_StaysInRange() =>
		NoiseSamples.Sample((x, y, z) => _noise.At(x, y, z)).ShouldAllBe(v => v >= -1 && v <= 1);

	[Fact]
	public void Layered_StaysInRangeInEveryDimension()
	{
		NoiseSamples.Sample((x, _, _) => _noise.Layered(x)).ShouldAllBe(v => v >= -1 && v <= 1);
		NoiseSamples.Sample((x, y, _) => _noise.Layered(x, y)).ShouldAllBe(v => v >= -1 && v <= 1);
		NoiseSamples
			.Sample((x, y, z) => _noise.Layered(x, y, z))
			.ShouldAllBe(v => v >= -1 && v <= 1);
	}

	[Fact]
	public void Warped_StaysInRange()
	{
		NoiseSamples
			.Sample((x, y, _) => _noise.Warped(x, y, 3, 2))
			.ShouldAllBe(v => v >= -1 && v <= 1);
		NoiseSamples
			.Sample((x, y, z) => _noise.Warped(x, y, z, 3))
			.ShouldAllBe(v => v >= -1 && v <= 1);
	}

	[Fact]
	public void Loop_StaysInRange() =>
		NoiseSamples.Sample((x, _, _) => _noise.Loop(x, 16)).ShouldAllBe(v => v >= -1 && v <= 1);

	[Fact]
	public void Tiled_StaysInRange() =>
		NoiseSamples
			.Sample((x, y, _) => _noise.Tiled(x, y, 16, 16))
			.ShouldAllBe(v => v >= -1 && v <= 1);

	[Fact]
	public void Turbulence_StaysInZeroToOne() =>
		NoiseSamples
			.Sample((x, y, _) => _noise.Turbulence(x, y))
			.ShouldAllBe(v => v >= 0 && v <= 1);

	[Fact]
	public void Ridged_StaysInZeroToOne() =>
		NoiseSamples.Sample((x, y, _) => _noise.Ridged(x, y)).ShouldAllBe(v => v >= 0 && v <= 1);

	[Fact]
	public void Ridged_ReachesHighCrestsAndLowValleys()
	{
		double[] values = NoiseSamples.Sample((x, y, _) => _noise.Ridged(x, y));

		values.Max().ShouldBeGreaterThan(0.6);
		values.Min().ShouldBeLessThan(0.05);
	}

	[Fact]
	public void Smoothness_HoldsInOneTwoAndThreeDimensions()
	{
		NoiseSamples
			.LargestStep((x, _, _) => _noise.At(x), SMOOTH_STEP)
			.ShouldBeLessThan(SMOOTH_LIMIT);
		NoiseSamples
			.LargestStep((x, y, _) => _noise.At(x, y), SMOOTH_STEP)
			.ShouldBeLessThan(SMOOTH_LIMIT);
		NoiseSamples
			.LargestStep((x, y, z) => _noise.At(x, y, z), SMOOTH_STEP)
			.ShouldBeLessThan(SMOOTH_LIMIT);
	}

	[Fact]
	public void Smoothness_AlsoHoldsAcrossSimplexCellBorders()
	{
		NoiseSamples
			.LargestStep((x, y, _) => _noise.Layered(x, y), SMOOTH_STEP)
			.ShouldBeLessThan(SMOOTH_LIMIT);
		NoiseSamples
			.LargestStep((x, y, _) => _noise.Warped(x, y, 1), SMOOTH_STEP)
			.ShouldBeLessThan(SMOOTH_LIMIT);
	}

	[Fact]
	public void Variety_MeanIsNearZeroAndValuesReachBeyondHalf()
	{
		double[] one = NoiseSamples.Sample((x, _, _) => _noise.At(x));
		double[] two = NoiseSamples.Sample((x, y, _) => _noise.At(x, y));
		double[] three = NoiseSamples.Sample((x, y, z) => _noise.At(x, y, z));

		one.Average().ShouldBe(0, 0.05);
		two.Average().ShouldBe(0, 0.05);
		three.Average().ShouldBe(0, 0.05);
		one.Max().ShouldBeGreaterThan(0.5);
		two.Max().ShouldBeGreaterThan(0.5);
		three.Max().ShouldBeGreaterThan(0.5);
		two.Min().ShouldBeLessThan(-0.5);
		three.Min().ShouldBeLessThan(-0.5);
	}

	[Fact]
	public void DifferentSeeds_GiveDifferentNoise()
	{
		Noise other = new(new Seed(43));

		NoiseSamples
			.LargestGap((x, y, _) => _noise.At(x, y), (x, y, _) => other.At(x, y))
			.ShouldBeGreaterThan(0.5);
		NoiseSamples
			.LargestGap((x, _, _) => _noise.At(x), (x, _, _) => other.At(x))
			.ShouldBeGreaterThan(0.5);
	}

	[Fact]
	public void SameSeed_GivesTheSameNoise()
	{
		Noise same = new(new Seed(42));

		NoiseSamples
			.LargestGap((x, y, z) => _noise.At(x, y, z), (x, y, z) => same.At(x, y, z))
			.ShouldBe(0);
	}

	[Fact]
	public void Frequency_ScalesTheFeatures()
	{
		Noise doubled = new(new Seed(42), 2);

		NoiseSamples
			.LargestGap((x, y, _) => doubled.At(x, y), (x, y, _) => _noise.At(2 * x, 2 * y))
			.ShouldBeLessThan(1e-12);
		NoiseSamples
			.LargestGap(
				(x, y, z) => doubled.At(x, y, z),
				(x, y, z) => _noise.At(2 * x, 2 * y, 2 * z)
			)
			.ShouldBeLessThan(1e-12);
		NoiseSamples
			.LargestGap((x, _, _) => doubled.At(x), (x, _, _) => _noise.At(2 * x))
			.ShouldBeLessThan(1e-12);
	}

	[Fact]
	public void Frequency_AndSeed_AreExposed()
	{
		Noise noise = new(new Seed(9), 3.5);

		noise.Frequency.ShouldBe(3.5);
		noise.Seed.ShouldBe(new Seed(9));
	}

	[Fact]
	public void FloatOverloads_AgreeWithDouble()
	{
		NoiseSamples
			.LargestGap(
				(x, y, z) => _noise.At((float)x, (float)y, (float)z),
				(x, y, z) => _noise.At((double)(float)x, (double)(float)y, (double)(float)z)
			)
			.ShouldBeLessThan(1e-4);
		NoiseSamples
			.LargestGap(
				(x, y, _) => _noise.Layered((float)x, (float)y),
				(x, y, _) => _noise.Layered((double)(float)x, (double)(float)y)
			)
			.ShouldBeLessThan(1e-4);
		NoiseSamples
			.LargestGap(
				(x, y, _) => _noise.Tiled((float)x, (float)y, 16f, 16f),
				(x, y, _) => _noise.Tiled((double)(float)x, (double)(float)y, 16, 16)
			)
			.ShouldBeLessThan(1e-4);
		NoiseSamples
			.LargestGap(
				(x, _, _) => _noise.Loop((float)x, 16f),
				(x, _, _) => _noise.Loop((double)(float)x, 16)
			)
			.ShouldBeLessThan(1e-4);
		NoiseSamples
			.LargestGap(
				(x, y, _) => _noise.Warped((float)x, (float)y, 2f),
				(x, y, _) => _noise.Warped((double)(float)x, (double)(float)y, 2)
			)
			.ShouldBeLessThan(1e-4);
	}

	[Fact]
	public void Layered_WithOneLayerEqualsPlainNoise() =>
		NoiseSamples
			.LargestGap((x, y, _) => _noise.Layered(x, y, 1), (x, y, _) => _noise.At(x, y))
			.ShouldBe(0);

	[Fact]
	public void Layered_MoreLayersAddDetail() =>
		NoiseSamples
			.LargestGap((x, y, _) => _noise.Layered(x, y, 4), (x, y, _) => _noise.At(x, y))
			.ShouldBeGreaterThan(0.2);

	[Fact]
	public void Warped_WithoutStrengthEqualsPlainNoiseAndWithStrengthDiffers()
	{
		NoiseSamples
			.LargestGap((x, y, _) => _noise.Warped(x, y, 0), (x, y, _) => _noise.At(x, y))
			.ShouldBe(0);
		NoiseSamples
			.LargestGap((x, y, _) => _noise.Warped(x, y, 2), (x, y, _) => _noise.At(x, y))
			.ShouldBeGreaterThan(0.1);
	}

	[Fact]
	public void Loop_RepeatsExactlyEveryPeriod() =>
		NoiseSamples
			.LargestGap((x, _, _) => _noise.Loop(x, 8), (x, _, _) => _noise.Loop(x + 8, 8))
			.ShouldBeLessThan(1e-9);

	[Fact]
	public void Loop_IsContinuousAcrossTheWrap()
	{
		_noise.Loop(8 - 1e-7, 8).ShouldBe(_noise.Loop(8 + 1e-7, 8), SMOOTH_LIMIT * 1e-2);
		_noise.Loop(-1e-7, 8).ShouldBe(_noise.Loop(1e-7, 8), SMOOTH_LIMIT * 1e-2);
		NoiseSamples
			.LargestStep((x, _, _) => _noise.Loop(x, 8), SMOOTH_STEP)
			.ShouldBeLessThan(SMOOTH_LIMIT);
	}

	[Fact]
	public void Loop_FollowsFrequencyForItsCellCount()
	{
		Noise fine = new(new Seed(42), 4);

		NoiseSamples
			.LargestGap((x, _, _) => fine.Loop(x, 3), (x, _, _) => fine.Loop(x + 3, 3))
			.ShouldBeLessThan(1e-9);
		NoiseSamples
			.LargestGap((x, _, _) => fine.Loop(x, 3), (x, _, _) => _noise.Loop(x, 3))
			.ShouldBeGreaterThan(0.1);
	}

	[Fact]
	public void Loop_ShorterThanOneCellStillLoops() =>
		new Noise(new Seed(42), 0.01)
			.Loop(0.3, 1)
			.ShouldBe(new Noise(new Seed(42), 0.01).Loop(1.3, 1), 1e-9);

	[Fact]
	public void Tiled_RepeatsAtBothEdges()
	{
		NoiseSamples
			.LargestGap(
				(x, y, _) => _noise.Tiled(x, y, 8, 6),
				(x, y, _) => _noise.Tiled(x + 8, y, 8, 6)
			)
			.ShouldBeLessThan(1e-9);
		NoiseSamples
			.LargestGap(
				(x, y, _) => _noise.Tiled(x, y, 8, 6),
				(x, y, _) => _noise.Tiled(x, y + 6, 8, 6)
			)
			.ShouldBeLessThan(1e-9);
	}

	[Fact]
	public void Tiled_IsContinuousAcrossTheEdges()
	{
		_noise.Tiled(8 - 1e-7, 2.5, 8, 6).ShouldBe(_noise.Tiled(1e-7, 2.5, 8, 6), 1e-4);
		_noise.Tiled(3.5, 6 - 1e-7, 8, 6).ShouldBe(_noise.Tiled(3.5, 1e-7, 8, 6), 1e-4);
		NoiseSamples
			.LargestStep((x, y, _) => _noise.Tiled(x, y, 8, 6), SMOOTH_STEP)
			.ShouldBeLessThan(SMOOTH_LIMIT);
	}

	[Fact]
	public void Fill_MatchesSingleLookups()
	{
		float[] grid = new float[6 * 4];
		_noise.Fill(grid, 6, 4, -2.5f, 7.25f, 0.4f);

		grid[(3 * 6) + 5].ShouldBe(_noise.At(-2.5f + (5 * 0.4f), 7.25f + (3 * 0.4f)));
		grid[0].ShouldBe(_noise.At(-2.5f, 7.25f));
	}

	[Fact]
	public void FillLayered_MatchesSingleLookups()
	{
		float[] grid = new float[6 * 4];
		_noise.FillLayered(grid, 6, 4, -2.5f, 7.25f, 0.4f, 3);

		grid[(2 * 6) + 4]
			.ShouldBe((float)_noise.Layered(-2.5f + (4 * 0.4f), 7.25f + (2 * 0.4f), 3));
	}

	[Fact]
	public void Fill_OnlyWritesTheGrid()
	{
		float[] grid = new float[10];
		Array.Fill(grid, 99f);
		_noise.Fill(grid, 2, 3, 0, 0, 1);

		grid[6..].ShouldAllBe(v => v == 99f);
		grid[..6].ShouldAllBe(v => v >= -1 && v <= 1);
	}

	[Fact]
	public void Fill_RejectsAGridThatDoesNotFit()
	{
		Should.Throw<ArgumentException>(() => _noise.Fill(new float[5], 2, 3, 0, 0, 1));
		Should.Throw<ArgumentOutOfRangeException>(() => _noise.Fill(new float[5], -1, 3, 0, 0, 1));
	}

	[Fact]
	public void BadArguments_Throw()
	{
		Should.Throw<ArgumentOutOfRangeException>(() => new Noise(new Seed(1), 0));
		Should.Throw<ArgumentOutOfRangeException>(() => new Noise(new Seed(1), double.NaN));
		Should.Throw<ArgumentOutOfRangeException>(() => _noise.Layered(1.0, 2.0, 0));
		Should.Throw<ArgumentOutOfRangeException>(() => _noise.Loop(1, 0));
		Should.Throw<ArgumentOutOfRangeException>(() => _noise.Tiled(1, 1, 4, -1));
	}
}
