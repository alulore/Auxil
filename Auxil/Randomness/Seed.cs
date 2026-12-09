using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Auxil.Randomness;

/// <summary>
/// A fixed starting point for deterministic randomness. Keyed with <c>At</c>, one seed gives each
/// thing its own repeatable rolls. Immutable and thread-safe. Every single-value method returns
/// exactly what the first call on a fresh <see cref="Dice" /> from this seed would.
/// </summary>
/// <param name="Value">The raw seed value.</param>
[PublicAPI]
public readonly record struct Seed(ulong Value)
{
	/// <summary>
	/// Makes an unpredictable seed from the system random number generator. Use it to start a new
	/// world, and save the seed to replay that world later.
	/// </summary>
	public static Seed Fresh() =>
		new(BinaryPrimitives.ReadUInt64LittleEndian(RandomNumberGenerator.GetBytes(sizeof(ulong))));

	/// <summary>Makes a seed from text. The same text always gives the same seed on every platform.</summary>
	/// <param name="text">The text to hash, which must not be null.</param>
	public static Seed From(string text)
	{
		ArgumentNullException.ThrowIfNull(text);

		return new Seed(Mix.HashText(text));
	}

	/// <summary>Narrows the seed by one key. Order matters when keys are chained.</summary>
	/// <param name="a">The key.</param>
	public Seed At(SeedPart a) => new(Mix.Combine(Value, a.Bits));

	/// <summary>Narrows the seed by two keys, the same as <c>At(a).At(b)</c>.</summary>
	/// <param name="a">The first key.</param>
	/// <param name="b">The second key.</param>
	public Seed At(SeedPart a, SeedPart b) => At(a).At(b);

	/// <summary>Narrows the seed by three keys, the same as <c>At(a).At(b).At(c)</c>.</summary>
	/// <param name="a">The first key.</param>
	/// <param name="b">The second key.</param>
	/// <param name="c">The third key.</param>
	public Seed At(SeedPart a, SeedPart b, SeedPart c) => At(a).At(b).At(c);

	/// <summary>Narrows the seed by every key in order.</summary>
	/// <param name="parts">The keys.</param>
	public Seed At(params ReadOnlySpan<SeedPart> parts)
	{
		Seed seed = this;

		foreach (SeedPart part in parts)
		{
			seed = seed.At(part);
		}

		return seed;
	}

	/// <summary>Creates dice that start at the beginning of this seed's sequence.</summary>
	public Dice Dice() => new(this);

	/// <summary>Returns the first <see cref="Randomness.Dice.Double" /> of a fresh dice.</summary>
	public double Double() => new DiceCore(Value).NextDouble();

	/// <summary>Returns the first <see cref="Randomness.Dice.Float" /> of a fresh dice.</summary>
	public float Float() => new DiceCore(Value).NextFloat();

	/// <summary>Returns the first int range roll of a fresh dice.</summary>
	/// <param name="min">The smallest result.</param>
	/// <param name="maxExclusive">The bound the result stays below.</param>
	public int Range(int min, int maxExclusive) => new DiceCore(Value).RangeInt(min, maxExclusive);

	/// <summary>Returns the first long range roll of a fresh dice.</summary>
	/// <param name="min">The smallest result.</param>
	/// <param name="maxExclusive">The bound the result stays below.</param>
	public long Range(long min, long maxExclusive) =>
		new DiceCore(Value).RangeLong(min, maxExclusive);

	/// <summary>Returns the first double range roll of a fresh dice.</summary>
	/// <param name="min">The smallest result.</param>
	/// <param name="maxExclusive">The bound the result stays below.</param>
	public double Range(double min, double maxExclusive) =>
		new DiceCore(Value).RangeDouble(min, maxExclusive);

	/// <summary>Returns the first float range roll of a fresh dice.</summary>
	/// <param name="min">The smallest result.</param>
	/// <param name="maxExclusive">The bound the result stays below.</param>
	public float Range(float min, float maxExclusive) =>
		new DiceCore(Value).RangeFloat(min, maxExclusive);

	/// <summary>Returns the first chance roll of a fresh dice.</summary>
	/// <param name="probability">The chance of true, from 0 to 1.</param>
	public bool Chance(double probability) => new DiceCore(Value).Chance(probability);

	/// <summary>Returns the first bell roll of a fresh dice.</summary>
	/// <param name="mean">The centre of the bell.</param>
	/// <param name="spread">The standard deviation. Results stay within 6 spreads of the mean.</param>
	public double Bell(double mean, double spread) => new DiceCore(Value).Bell(mean, spread);

	/// <summary>Returns the first float bell roll of a fresh dice.</summary>
	/// <param name="mean">The centre of the bell.</param>
	/// <param name="spread">The standard deviation. Results stay within 6 spreads of the mean.</param>
	public float Bell(float mean, float spread) => new DiceCore(Value).BellFloat(mean, spread);
}
