namespace Auxil.Maths;

/// <summary>
/// Exponential, logarithm, power, trigonometric and arctangent functions that give the same bits on
/// every machine, operating system and .NET version. <c>Math.Sin</c> and friends call the platform's math
/// library, so their last bit can differ between machines; these never do. Use them wherever a result
/// feeds saved or shared state (seeded worlds, replays, lock-step simulation).
/// </summary>
/// <remarks>
/// <para>
/// Only <c>+ - * /</c>, comparisons, <c>Math.Floor</c>, <c>Math.Abs</c>, <c>Math.Sqrt</c>, <c>Math.CopySign</c>
/// and bit conversions are used. Those are exactly rounded by IEEE 754, so the results are identical
/// everywhere. Fused multiply-add is never used. Intermediate values are carried as pairs of doubles
/// (double-double: Knuth's TwoSum, Dekker's TwoProduct with Veltkamp splitting), which makes every function
/// accurate to about 1 ulp (the unit in the last place), and most to 0.5 ulp.
/// </para>
/// <para>
/// The techniques are the textbook ones: Cody and Waite style additive range reduction with the
/// constant split in parts (<c>Exp</c>, <c>Exp2</c>, trigonometry), Taylor polynomials evaluated with
/// Horner's rule on the reduced range, the <c>2·atanh((m − c) / (m + c))</c> series around a table of
/// logarithms for <c>Log</c> (Tang, "Table-driven implementation of the logarithm function", 1990),
/// a table of arctangents with the addition formula for <c>Atan</c>, and Payne and Hanek style reduction
/// with a stored 1200-bit <c>2/π</c> for huge arguments. Special values follow <c>Math</c>: NaN stays NaN,
/// <c>Log</c> of a negative number is NaN, <c>Pow</c> follows IEEE 754-2008 <c>pow</c> and
/// <c>Atan2</c> the usual signed zero and infinity rules.
/// </para>
/// <para>
/// Changing any constant changes saved results, so treat the output as saved data. There are only
/// <c>double</c> overloads, like <c>System.Math</c>: a <c>float</c> overload would be chosen for a plain integer
/// argument such as <c>Sin(1)</c> and silently lose precision.
/// </para>
/// </remarks>
[PublicAPI]
public static partial class ExactMath
{
	private const double TWO_POW_1023 = 8.98846567431158e307;
	private const double TWO_POW_MINUS_1000 = 9.332636185032189e-302;

	/// <summary>The square root. <c>Math.Sqrt</c> is exactly rounded by IEEE 754, so it is already the same everywhere.</summary>
	/// <param name="x">The number.</param>
	public static double Sqrt(double x) => Math.Sqrt(x);

	private static double PowerOfTwo(int exponent) =>
		BitConverter.Int64BitsToDouble((long)(exponent + 1023) << 52);

	private static double ScaleExact(double value, int exponent)
	{
		if (exponent > 1023)
		{
			return (value * TWO_POW_1023) * PowerOfTwo(Math.Min(exponent - 1023, 1023));
		}

		if (exponent < -1000)
		{
			return (value * TWO_POW_MINUS_1000) * PowerOfTwo(Math.Max(exponent + 1000, -1022));
		}

		return value * PowerOfTwo(exponent);
	}

	private static double Polynomial(ReadOnlySpan<double> coefficients, double x)
	{
		double sum = coefficients[^1];

		for (int i = coefficients.Length - 2; i >= 0; i--)
		{
			sum = (sum * x) + coefficients[i];
		}

		return sum;
	}
}
