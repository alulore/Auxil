namespace Auxil.Randomness;

/// <summary>
/// A repeatable stream of random values from a <see cref="Randomness.Seed" />. The same seed gives
/// the same values on every platform. NOT thread-safe: give each thread its own dice.
/// </summary>
[PublicAPI]
public sealed class Dice
{
	private DiceCore _core;

	/// <summary>Creates dice at the start of the seed's sequence.</summary>
	/// <param name="seed">The seed to roll from.</param>
	public Dice(Seed seed)
	{
		Seed = seed;
		_core = new DiceCore(seed.Value);
	}

	/// <summary>The seed this dice rolls from.</summary>
	public Seed Seed { get; }

	/// <summary>How many raw draws have been made. Setting it rewinds or skips ahead.</summary>
	public ulong Position
	{
		get => _core.Position;
		set => _core.Position = value;
	}

	/// <summary>Restores dice from a saved state.</summary>
	/// <param name="state">The state from <see cref="Save" />.</param>
	public static Dice Load(DiceState state) =>
		new(new Seed(state.Seed)) { Position = state.Position };

	/// <summary>Captures the seed and position so the dice can be restored later.</summary>
	public DiceState Save() => new(Seed.Value, Position);

	/// <summary>Returns the next raw 64 bits.</summary>
	public ulong Bits() => _core.NextBits();

	/// <summary>Returns a double in [0, 1).</summary>
	public double Double() => _core.NextDouble();

	/// <summary>Returns a float in [0, 1).</summary>
	public float Float() => _core.NextFloat();

	/// <summary>Returns an unbiased int from min up to but not including the maximum.</summary>
	/// <param name="min">The smallest result.</param>
	/// <param name="maxExclusive">The bound the result stays below. Must be greater than min.</param>
	public int Range(int min, int maxExclusive) => _core.RangeInt(min, maxExclusive);

	/// <summary>Returns an unbiased long from min up to but not including the maximum.</summary>
	/// <param name="min">The smallest result.</param>
	/// <param name="maxExclusive">The bound the result stays below. Must be greater than min.</param>
	public long Range(long min, long maxExclusive) => _core.RangeLong(min, maxExclusive);

	/// <summary>Returns a double from min up to but not including the maximum.</summary>
	/// <param name="min">The smallest result.</param>
	/// <param name="maxExclusive">The bound the result stays below. Must be greater than min.</param>
	public double Range(double min, double maxExclusive) => _core.RangeDouble(min, maxExclusive);

	/// <summary>Returns a float from min up to but not including the maximum.</summary>
	/// <param name="min">The smallest result.</param>
	/// <param name="maxExclusive">The bound the result stays below. Must be greater than min.</param>
	public float Range(float min, float maxExclusive) => _core.RangeFloat(min, maxExclusive);

	/// <summary>Returns true with the given probability. 0 is never true and 1 is always true.</summary>
	/// <param name="probability">The chance of true, from 0 to 1.</param>
	public bool Chance(double probability) => _core.Chance(probability);

	/// <summary>
	/// Returns an approximately normal value, built only from integer sums so it matches on every
	/// platform. The result is never more than 6 spreads from the mean.
	/// </summary>
	/// <param name="mean">The centre of the bell.</param>
	/// <param name="spread">The standard deviation. Must be finite and not negative.</param>
	public double Bell(double mean, double spread) => _core.Bell(mean, spread);

	/// <summary>Returns an approximately normal float, never more than 6 spreads from the mean.</summary>
	/// <param name="mean">The centre of the bell.</param>
	/// <param name="spread">The standard deviation. Must be finite and not negative.</param>
	public float Bell(float mean, float spread) => _core.BellFloat(mean, spread);

	/// <summary>Returns a random item from the list.</summary>
	/// <param name="items">The items, which must not be empty.</param>
	public T Pick<T>(IReadOnlyList<T> items)
	{
		ArgumentNullException.ThrowIfNull(items);
		ThrowIfEmpty(items.Count, nameof(items));

		return items[Range(0, items.Count)];
	}

	/// <summary>Returns a random item from the span.</summary>
	/// <param name="items">The items, which must not be empty.</param>
	public T Pick<T>(ReadOnlySpan<T> items)
	{
		ThrowIfEmpty(items.Length, nameof(items));

		return items[Range(0, items.Length)];
	}

	/// <summary>Returns an item chosen in proportion to its weight. Zero-weight items are never chosen.</summary>
	/// <param name="items">The items, which must not be empty.</param>
	/// <param name="weight">Gives each item's weight: finite and not negative, with a positive total.</param>
	public T Weighted<T>(IReadOnlyList<T> items, Func<T, double> weight)
	{
		ArgumentNullException.ThrowIfNull(items);
		ArgumentNullException.ThrowIfNull(weight);
		ThrowIfEmpty(items.Count, nameof(items));

		double total = 0;

		foreach (T item in items)
		{
			double w = weight(item);

			if (!double.IsFinite(w) || w < 0)
			{
				throw new ArgumentException(
					"Weights must be finite and not negative.",
					nameof(weight)
				);
			}

			total += w;
		}

		if (!(total > 0) || !double.IsFinite(total))
		{
			throw new ArgumentException(
				"The total weight must be positive and finite.",
				nameof(weight)
			);
		}

		double roll = Double() * total;
		double running = 0;
		T last = items[0];

		foreach (T item in items)
		{
			double w = weight(item);

			if (w <= 0)
			{
				continue;
			}

			running += w;
			last = item;

			if (running > roll)
			{
				return item;
			}
		}

		return last;
	}

	/// <summary>Shuffles the list in place with Fisher-Yates.</summary>
	/// <param name="items">The list to shuffle.</param>
	public void Shuffle<T>(IList<T> items)
	{
		ArgumentNullException.ThrowIfNull(items);

		for (int i = items.Count - 1; i > 0; i--)
		{
			int j = Range(0, i + 1);
			(items[i], items[j]) = (items[j], items[i]);
		}
	}

	/// <summary>Shuffles the span in place with Fisher-Yates.</summary>
	/// <param name="items">The span to shuffle.</param>
	public void Shuffle<T>(Span<T> items)
	{
		for (int i = items.Length - 1; i > 0; i--)
		{
			int j = Range(0, i + 1);
			(items[i], items[j]) = (items[j], items[i]);
		}
	}

	/// <summary>Wraps this dice as a <see cref="Random" />. Draws advance this dice.</summary>
	public Random AsRandom() => new DiceRandom(this);

	private static void ThrowIfEmpty(int count, string parameterName)
	{
		if (count == 0)
		{
			throw new ArgumentException("There must be at least one item.", parameterName);
		}
	}
}
