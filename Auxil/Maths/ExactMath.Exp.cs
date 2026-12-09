namespace Auxil.Maths;

public static partial class ExactMath
{
	private const double INV_LN2 = 1.4426950408889634;
	private const double LN2_A = 0.6931471805598903;
	private const double LN2_B = 5.49792301870721e-14;
	private const double LN2_C = 1.1612227229362532e-26;
	private const double LN2_HIGH = 0.6931471805599453;
	private const double LN2_LOW = 2.3190468138462996e-17;
	private const double EXP_OVERFLOW = 710.0;
	private const double EXP_UNDERFLOW = -746.0;

	private static readonly double[] ExpTail =
	[
		0.16666666666666666,
		0.041666666666666664,
		0.008333333333333333,
		0.001388888888888889,
		0.0001984126984126984,
		2.48015873015873e-05,
		2.7557319223985893e-06,
		2.755731922398589e-07,
		2.505210838544172e-08,
		2.08767569878681e-09,
		1.6059043836821613e-10,
		1.1470745597729725e-11,
		7.647163731819816e-13,
		4.779477332387385e-14,
	];

	/// <summary>
	/// e raised to <paramref name="x" />. Accurate to better than 1 ulp (0.5 ulp plus a tiny error) and
	/// identical on every machine. <c>Exp(0)</c> is exactly 1.
	/// </summary>
	/// <param name="x">The exponent. NaN gives NaN, above about 709.78 gives <c>+∞</c>, below about -745.13 gives 0.</param>
	public static double Exp(double x)
	{
		if (double.IsNaN(x))
		{
			return x;
		}

		if (x > EXP_OVERFLOW)
		{
			return double.PositiveInfinity;
		}

		return x < EXP_UNDERFLOW ? 0.0 : ExpOfParts(x, 0.0);
	}

	/// <inheritdoc cref="Exp(double)" />
	public static float Exp(float x) => (float)Exp((double)x);

	/// <summary>
	/// 2 raised to <paramref name="x" />. Exact for whole numbers and accurate to better than 1 ulp
	/// otherwise, identical on every machine.
	/// </summary>
	/// <param name="x">The exponent. NaN gives NaN, 1024 and above gives <c>+∞</c>, below about -1075 gives 0.</param>
	public static double Exp2(double x)
	{
		if (double.IsNaN(x))
		{
			return x;
		}

		if (x >= 1024.0)
		{
			return double.PositiveInfinity;
		}

		if (x < -1080.0)
		{
			return 0.0;
		}

		double whole = Math.Floor(x + 0.5);
		double rest = x - whole;
		double high = DoubleDouble.TwoProduct(rest, LN2_HIGH, out double error);
		error += rest * LN2_LOW;
		high = DoubleDouble.FastTwoSum(high, error, out double low);
		return ScaleExact(ExpOfReduced(high, low), (int)whole);
	}

	/// <inheritdoc cref="Exp2(double)" />
	public static float Exp2(float x) => (float)Exp2((double)x);

	private static double ExpOfParts(double high, double low)
	{
		double whole = Math.Floor((high * INV_LN2) + 0.5);
		double reduced = high - (whole * LN2_A);
		double sum = DoubleDouble.TwoSum(reduced, -(whole * LN2_B), out double error);
		double rest = (error - (whole * LN2_C)) + low;
		sum = DoubleDouble.FastTwoSum(sum, rest, out double restLow);
		return ScaleExact(ExpOfReduced(sum, restLow), (int)whole);
	}

	private static double ExpOfReduced(double high, double low)
	{
		double squareHigh = DoubleDouble.TwoProduct(high, high, out double squareError);
		double halfSquare = squareHigh * 0.5;
		double tail = high * high * high * Polynomial(ExpTail, high);
		double sum = DoubleDouble.TwoSum(high, halfSquare, out double sumError);
		double rest = sumError + ((squareError * 0.5) + (high * low)) + low + tail;
		double onePlus = DoubleDouble.TwoSum(1.0, sum, out double onePlusError);
		return onePlus + (onePlusError + rest);
	}
}
