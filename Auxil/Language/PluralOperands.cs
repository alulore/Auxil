namespace Auxil.Language;

/// <summary>
/// The CLDR plural operands of a number, as it is written. They are decimals so a long and a
/// decimal with 28 digits both fit.
/// </summary>
internal readonly struct PluralOperands
{
	private static readonly decimal[] Powers = BuildPowers();

	private PluralOperands(decimal n, decimal i, int v, int w, decimal f, decimal t)
	{
		N = n;
		I = i;
		V = v;
		W = w;
		F = f;
		T = t;
	}

	/// <summary>The absolute value.</summary>
	public decimal N { get; }

	/// <summary>The integer digits.</summary>
	public decimal I { get; }

	/// <summary>The number of visible fraction digits, with trailing zeros.</summary>
	public int V { get; }

	/// <summary>The number of visible fraction digits, without trailing zeros.</summary>
	public int W { get; }

	/// <summary>The visible fraction digits as an integer, with trailing zeros.</summary>
	public decimal F { get; }

	/// <summary>The visible fraction digits as an integer, without trailing zeros.</summary>
	public decimal T { get; }

	/// <summary>The compact exponent. Always 0: numbers are never written in compact form here.</summary>
	public int E { get; }

	/// <summary>Operands of a whole number.</summary>
	public static PluralOperands From(long value)
	{
		decimal n = Math.Abs((decimal)value);
		return new PluralOperands(n, n, 0, 0, 0, 0);
	}

	/// <summary>Operands of a decimal; the scale of the decimal is the number of visible fraction digits.</summary>
	public static PluralOperands From(decimal value)
	{
		decimal n = Math.Abs(value);
		decimal whole = decimal.Truncate(n);
		int v = n.Scale;
		decimal f = (n - whole) * Powers[v];
		decimal t = f;
		int w = v;

		while (w > 0 && t % 10 == 0)
		{
			t /= 10;
			w--;
		}

		return new PluralOperands(n, whole, v, w, f, t);
	}

	private static decimal[] BuildPowers()
	{
		decimal[] powers = new decimal[29];
		powers[0] = 1;

		for (int i = 1; i < powers.Length; i++)
		{
			powers[i] = powers[i - 1] * 10;
		}

		return powers;
	}
}
