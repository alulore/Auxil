using Auxil.Randomness;

namespace Auxil.Tests.Procedural;

/// <summary>Shared sample positions and statistics for the noise tests.</summary>
internal static class NoiseSamples
{
	internal const int COUNT = 100_000;
	internal const double SPREAD = 1000;

	/// <summary>Deterministic random positions, so a failure reproduces.</summary>
	internal static (double X, double Y, double Z)[] Positions(int count = COUNT)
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
	internal static double LargestStep(Func<double, double, double, double> sample, double step)
	{
		(double X, double Y, double Z)[] positions = Positions();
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
		Func<double, double, double, double> second
	)
	{
		(double X, double Y, double Z)[] positions = Positions();
		double largest = 0;

		foreach ((double x, double y, double z) in positions)
		{
			largest = Math.Max(largest, Math.Abs(first(x, y, z) - second(x, y, z)));
		}

		return largest;
	}
}
