namespace Auxil.Randomness;

/// <summary>Every dice algorithm, on plain fields so a seed can roll once without allocating.</summary>
internal struct DiceCore
{
	private const double DOUBLE_SCALE = 1.0 / (1UL << 53);
	private const float FLOAT_SCALE = 1f / (1 << 24);
	private const double BELL_SCALE = 4294967296.0;
	private const int BELL_DRAWS = 6;

	internal DiceCore(ulong seed, ulong position = 0)
	{
		Seed = seed;
		Position = position;
	}

	internal ulong Seed { get; }

	internal ulong Position { get; set; }

	internal ulong NextBits() => Mix.Draw(Seed, Position++);

	internal static double ToUnit(ulong bits) => (bits >> 11) * DOUBLE_SCALE;

	internal double NextDouble() => ToUnit(NextBits());

	internal float NextFloat() => (NextBits() >> 40) * FLOAT_SCALE;

	internal int RangeInt(int min, int maxExclusive)
	{
		ThrowIfEmptyRange(min, maxExclusive);

		return unchecked((int)(min + (long)Below((ulong)((long)maxExclusive - min))));
	}

	internal long RangeLong(long min, long maxExclusive)
	{
		ThrowIfEmptyRange(min, maxExclusive);

		return unchecked(min + (long)Below(unchecked((ulong)maxExclusive - (ulong)min)));
	}

	internal double RangeDouble(double min, double maxExclusive)
	{
		ThrowIfBadRange(min, maxExclusive);

		double value = min + (NextDouble() * (maxExclusive - min));
		return value < maxExclusive ? value : Math.BitDecrement(maxExclusive);
	}

	internal float RangeFloat(float min, float maxExclusive)
	{
		ThrowIfBadRange(min, maxExclusive);

		float value = min + ((float)NextDouble() * (maxExclusive - min));
		return value < maxExclusive ? value : MathF.BitDecrement(maxExclusive);
	}

	internal bool Chance(double probability)
	{
		if (double.IsNaN(probability) || probability is < 0 or > 1)
		{
			throw new ArgumentOutOfRangeException(
				nameof(probability),
				probability,
				"Probability must be between 0 and 1."
			);
		}

		return NextDouble() < probability;
	}

	internal double Bell(double mean, double spread)
	{
		ThrowIfBadSpread(spread);

		ulong sum = 0;

		for (int i = 0; i < BELL_DRAWS; i++)
		{
			ulong bits = NextBits();
			sum += (bits >> 32) + (bits & 0xFFFFFFFF);
		}

		return mean + (spread * ((sum / BELL_SCALE) - BELL_DRAWS));
	}

	internal float BellFloat(float mean, float spread)
	{
		ThrowIfBadSpread(spread);

		return mean + (spread * (float)Bell(0, 1));
	}

	/// <summary>Lemire's multiply-and-reject: an unbiased value in [0, range).</summary>
	private ulong Below(ulong range)
	{
		ulong high = Math.BigMul(NextBits(), range, out ulong low);

		if (low < range)
		{
			ulong threshold = (0 - range) % range;

			while (low < threshold)
			{
				high = Math.BigMul(NextBits(), range, out low);
			}
		}

		return high;
	}

	private static void ThrowIfEmptyRange<T>(T min, T maxExclusive)
		where T : IComparable<T>
	{
		if (maxExclusive.CompareTo(min) <= 0)
		{
			throw new ArgumentOutOfRangeException(
				nameof(maxExclusive),
				maxExclusive,
				"The maximum must be greater than the minimum."
			);
		}
	}

	private static void ThrowIfBadRange(double min, double maxExclusive)
	{
		if (!double.IsFinite(min) || !double.IsFinite(maxExclusive))
		{
			throw new ArgumentOutOfRangeException(nameof(min), "The range must be finite.");
		}

		ThrowIfEmptyRange(min, maxExclusive);
	}

	private static void ThrowIfBadSpread(double spread)
	{
		if (!double.IsFinite(spread) || spread < 0)
		{
			throw new ArgumentOutOfRangeException(
				nameof(spread),
				spread,
				"The spread must be finite and not negative."
			);
		}
	}
}
