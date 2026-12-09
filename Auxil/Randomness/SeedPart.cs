namespace Auxil.Randomness;

/// <summary>
/// One key that narrows a <see cref="Randomness.Seed" />, such as a name or an id.
/// Text, ints and longs convert implicitly; text "12" and number 12 give different parts.
/// </summary>
[PublicAPI]
public readonly record struct SeedPart
{
	private SeedPart(ulong bits)
	{
		Bits = bits;
	}

	internal ulong Bits { get; }

	/// <summary>Uses the given bits as the part, without mixing them.</summary>
	/// <param name="bits">The bits to use as-is.</param>
	public static SeedPart FromBits(ulong bits) => new(bits);

	/// <summary>Makes a part from text.</summary>
	/// <param name="text">The text, which must not be null.</param>
	public static implicit operator SeedPart(string text)
	{
		ArgumentNullException.ThrowIfNull(text);

		return new SeedPart(Mix.PartOfText(text));
	}

	/// <summary>Makes a part from a number.</summary>
	/// <param name="value">The number.</param>
	public static implicit operator SeedPart(int value) => new(Mix.PartOfNumber(value));

	/// <summary>Makes a part from a number.</summary>
	/// <param name="value">The number.</param>
	public static implicit operator SeedPart(long value) => new(Mix.PartOfNumber(value));
}
