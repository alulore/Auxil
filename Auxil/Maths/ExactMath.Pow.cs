namespace Auxil.Maths;

public static partial class ExactMath
{
	private const double POW_LIMIT = 800.0;
	private const double TWO_POW_53 = 9007199254740992.0;

	/// <summary>
	/// <paramref name="x" /> raised to <paramref name="y" />, computed as <c>exp(y · log x)</c> with the logarithm
	/// and the product carried in double-double, so the result is accurate to about 1 ulp even for huge results.
	/// Exactly representable results such as <c>Pow(2, 10)</c> and <c>Pow(10, 15)</c> come out exact. Special
	/// values follow IEEE 754-2008 <c>pow</c> and <c>Math.Pow</c>: <c>Pow(x, 0)</c> and <c>Pow(1, y)</c> are 1 even for
	/// NaN, a negative base needs a whole number exponent (otherwise NaN) and gives a negative result for an
	/// odd one. Identical on every machine.
	/// </summary>
	/// <param name="x">The base.</param>
	/// <param name="y">The exponent.</param>
	public static double Pow(double x, double y)
	{
		if (y == 0.0 || x == 1.0)
		{
			return 1.0;
		}

		if (double.IsNaN(x) || double.IsNaN(y))
		{
			return double.NaN;
		}

		bool odd = IsOddInteger(y);

		if (x == 0.0 || double.IsInfinity(x))
		{
			return PowOfZeroOrInfinity(x, y, odd);
		}

		if (double.IsInfinity(y))
		{
			return PowOfInfiniteExponent(x, y);
		}

		bool negative = x < 0.0;

		if (negative && y != Math.Floor(y))
		{
			return double.NaN;
		}

		if (x == -1.0)
		{
			return odd ? -1.0 : 1.0;
		}

		double high = LogParts(Math.Abs(x), out double low);
		double estimate = y * high;

		if (estimate is > POW_LIMIT or < -POW_LIMIT)
		{
			return SignedPowLimit(estimate > 0.0, negative && odd);
		}

		double product = DoubleDouble.TwoProduct(y, high, out double error);
		error += y * low;
		product = DoubleDouble.FastTwoSum(product, error, out error);
		double result = ExpOfParts(product, error);
		return negative && odd ? -result : result;
	}

	/// <inheritdoc cref="Pow(double, double)" />
	public static float Pow(float x, float y) => (float)Pow((double)x, (double)y);

	private static double SignedPowLimit(bool overflow, bool negative)
	{
		double magnitude = overflow ? double.PositiveInfinity : 0.0;
		return negative ? -magnitude : magnitude;
	}

	private static bool IsOddInteger(double y) =>
		Math.Abs(y) < TWO_POW_53 && y == Math.Floor(y) && y - (2.0 * Math.Floor(y * 0.5)) != 0.0;

	private static double PowOfZeroOrInfinity(double x, double y, bool odd)
	{
		bool zero = x == 0.0;
		bool wantsInfinity = zero ? y < 0.0 : y > 0.0;
		double magnitude = wantsInfinity ? double.PositiveInfinity : 0.0;
		return odd && double.IsNegative(x) ? -magnitude : magnitude;
	}

	private static double PowOfInfiniteExponent(double x, double y)
	{
		double size = Math.Abs(x);

		if (size == 1.0)
		{
			return 1.0;
		}

		return (size > 1.0) == (y > 0.0) ? double.PositiveInfinity : 0.0;
	}
}
