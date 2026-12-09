namespace Auxil.Randomness;

/// <summary>A <see cref="Random" /> that draws from, and advances, a <see cref="Dice" />.</summary>
internal sealed class DiceRandom : Random
{
	private readonly Dice _dice;

	internal DiceRandom(Dice dice)
	{
		_dice = dice;
	}

	public override int Next() => _dice.Range(0, int.MaxValue);

	public override int Next(int maxValue)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(maxValue);

		return maxValue == 0 ? 0 : _dice.Range(0, maxValue);
	}

	public override int Next(int minValue, int maxValue)
	{
		ArgumentOutOfRangeException.ThrowIfGreaterThan(minValue, maxValue);

		return minValue == maxValue ? minValue : _dice.Range(minValue, maxValue);
	}

	public override long NextInt64() => _dice.Range(0L, long.MaxValue);

	public override long NextInt64(long maxValue)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(maxValue);

		return maxValue == 0 ? 0 : _dice.Range(0L, maxValue);
	}

	public override long NextInt64(long minValue, long maxValue)
	{
		ArgumentOutOfRangeException.ThrowIfGreaterThan(minValue, maxValue);

		return minValue == maxValue ? minValue : _dice.Range(minValue, maxValue);
	}

	public override double NextDouble() => _dice.Double();

	public override float NextSingle() => _dice.Float();

	public override void NextBytes(byte[] buffer) => NextBytes(buffer.AsSpan());

	public override void NextBytes(Span<byte> buffer)
	{
		for (int i = 0; i < buffer.Length; i += sizeof(ulong))
		{
			ulong bits = _dice.Bits();

			for (int b = 0; b < sizeof(ulong) && i + b < buffer.Length; b++)
			{
				buffer[i + b] = (byte)(bits >> (b * 8));
			}
		}
	}

	protected override double Sample() => _dice.Double();
}
