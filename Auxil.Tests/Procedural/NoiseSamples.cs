using System.Collections.Concurrent;
using Auxil.Randomness;

namespace Auxil.Tests.Procedural;

/// <summary>Shared sample positions and statistics for the noise tests.</summary>
internal static class NoiseSamples
{
	/// <summary>For checks that look for a rare event: a jump across a cell border, or a difference that must be exactly zero.</summary>
	internal const int COUNT = 100_000;

	/// <summary>For range and statistical checks, where every position tests the same thing.</summary>
	internal const int STATISTICAL_COUNT = 20_000;

	internal const double SPREAD = 1000;

	private static readonly ConcurrentDictionary<
		int,
		Lazy<(double X, double Y, double Z)[]>
	> Cache = new();

	/// <summary>Deterministic random positions, made once per count and shared; callers must not change them.</summary>
	internal static (double X, double Y, double Z)[] Positions(int count = COUNT) =>
		Cache
			.GetOrAdd(count, key => new Lazy<(double X, double Y, double Z)[]>(
				() => Generate(key),
				LazyThreadSafetyMode.ExecutionAndPublication
			))
			.Value;

	private static (double X, double Y, double Z)[] Generate(int count)
	{
		Dice dice = new Seed(2024).Dice();
		(double X, double Y, double Z)[] positions = new (double, double, double)[count];

		for (int i = 0; i < count; i++)
		{
			positions[i] = (
				dice.Range(-SPREAD, SPREAD),
				dice.Range(-SPREAD, SPREAD),
				dice.Range(-SPREAD, SPREAD)
			);
		}

		return positions;
	}

	internal static double[] Sample(Func<double, double, double, double> sample, int count = COUNT)
	{
		(double X, double Y, double Z)[] positions = Positions(count);
		double[] values = new double[count];

		for (int i = 0; i < count; i++)
		{
			values[i] = sample(positions[i].X, positions[i].Y, positions[i].Z);
		}

		return values;
	}

	/// <summary>The largest change in a function when x moves by <paramref name="step" />.</summary>
	internal static double LargestStep(
		Func<double, double, double, double> sample,
		double step,
		int count = COUNT
	)
	{
		(double X, double Y, double Z)[] positions = Positions(count);
		double largest = 0;

		foreach ((double x, double y, double z) in positions)
		{
			largest = Math.Max(largest, Math.Abs(sample(x + step, y, z) - sample(x, y, z)));
		}

		return largest;
	}

	/// <summary>The largest difference between two functions at the same positions.</summary>
	internal static double LargestGap(
		Func<double, double, double, double> first,
		Func<double, double, double, double> second,
		int count = COUNT
	)
	{
		(double X, double Y, double Z)[] positions = Positions(count);
		double largest = 0;

		foreach ((double x, double y, double z) in positions)
		{
			largest = Math.Max(largest, Math.Abs(first(x, y, z) - second(x, y, z)));
		}

		return largest;
	}
}
