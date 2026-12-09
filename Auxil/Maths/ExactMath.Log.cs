namespace Auxil.Maths;

public static partial class ExactMath
{
	private const double LOG2E_HIGH = 1.4426950408889634;
	private const double LOG2E_LOW = 2.0355273740931033e-17;
	private const double TWO_POW_54 = 18014398509481984.0;
	private const double SMALLEST_NORMAL = 2.2250738585072014e-308;
	private const long MANTISSA_MASK = 0xFFFFFFFFFFFFF;
	private const long ONE_BITS = 0x3FF0000000000000;

	private static readonly double[] LogSeries =
	[
		0.3333333333333333,
		0.2,
		0.14285714285714285,
		0.1111111111111111,
		0.09090909090909091,
		0.07692307692307693,
	];

	private static readonly double[] LogTableHigh =
	[
		-0.2876820724517809,
		-0.2076393647782445,
		-0.13353139262452263,
		-0.06453852113757118,
		0.0,
		0.06062462181643484,
		0.11778303565638346,
		0.17185025692665923,
		0.22314355131420976,
		0.27193371548364176,
		0.3184537311185346,
		0.3629054936893685,
		0.4054651081081644,
	];

	private static readonly double[] LogTableLow =
	[
		-2.607160616442564e-17,
		-1.2053243216686129e-17,
		3.664457663660085e-18,
		6.470486661692933e-18,
		0.0,
		2.6424025938726934e-18,
		-1.1971685747593677e-18,
		-6.0224538210113705e-18,
		-9.091270597324799e-18,
		7.83319637697442e-19,
		2.7114779367326236e-17,
		-2.1492361455310972e-17,
		-2.8811380259626426e-18,
	];

	/// <summary>
	/// The natural logarithm of <paramref name="x" />. Accurate to about 0.5 ulp and identical on every machine.
	/// </summary>
	/// <param name="x">The number. NaN and negative numbers give NaN, 0 gives <c>-∞</c>, <c>+∞</c> gives <c>+∞</c>.</param>
	public static double Log(double x)
	{
		if (!IsLoggable(x, out double special))
		{
			return special;
		}

		double high = LogParts(x, out double low);
		return high + low;
	}

	/// <inheritdoc cref="Log(double)" />
	public static float Log(float x) => (float)Log((double)x);

	/// <summary>
	/// The base 2 logarithm of <paramref name="x" />. Exact for powers of two, otherwise accurate to about
	/// 0.5 ulp, identical on every machine.
	/// </summary>
	/// <param name="x">The number. NaN and negative numbers give NaN, 0 gives <c>-∞</c>, <c>+∞</c> gives <c>+∞</c>.</param>
	public static double Log2(double x)
	{
		if (!IsLoggable(x, out double special))
		{
			return special;
		}

		double high = LogParts(x, out double low);
		double product = DoubleDouble.TwoProduct(high, LOG2E_HIGH, out double error);
		error += (high * LOG2E_LOW) + (low * LOG2E_HIGH);
		return product + error;
	}

	/// <inheritdoc cref="Log2(double)" />
	public static float Log2(float x) => (float)Log2((double)x);

	private static bool IsLoggable(double x, out double special)
	{
		special = x;

		if (double.IsNaN(x) || x == double.PositiveInfinity)
		{
			return false;
		}

		if (x < 0.0)
		{
			special = double.NaN;
			return false;
		}

		if (x == 0.0)
		{
			special = double.NegativeInfinity;
			return false;
		}

		return true;
	}

	private static double LogParts(double x, out double low)
	{
		int exponent = 0;

		if (x < SMALLEST_NORMAL)
		{
			x *= TWO_POW_54;
			exponent = -54;
		}

		long bits = BitConverter.DoubleToInt64Bits(x);
		exponent += (int)((bits >> 52) & 0x7FF) - 1023;
		double mantissa = BitConverter.Int64BitsToDouble((bits & MANTISSA_MASK) | ONE_BITS);

		if (mantissa >= 1.5)
		{
			mantissa *= 0.5;
			exponent++;
		}

		double step = Math.Floor((mantissa * 16.0) + 0.5);
		double center = step * 0.0625;
		int index = (int)step - 12;
		double difference = mantissa - center;
		double sumHigh = DoubleDouble.TwoSum(mantissa, center, out double sumLow);
		double ratio = difference / sumHigh;
		double product = DoubleDouble.TwoProduct(ratio, sumHigh, out double productError);
		double remainder = ((difference - product) - productError) - (ratio * sumLow);
		double ratioLow = remainder / sumHigh;
		double square = ratio * ratio;
		double correction = 2.0 * ratio * square * Polynomial(LogSeries, square);
		double high = DoubleDouble.TwoSum(2.0 * ratio, correction, out double error);
		error += 2.0 * ratioLow;
		high = DoubleDouble.FastTwoSum(high, error, out error);
		high = DoubleDouble.TwoSum(LogTableHigh[index], high, out double tableError);
		error += tableError + LogTableLow[index];

		if (exponent != 0)
		{
			double whole = DoubleDouble.TwoSum(exponent * LN2_A, high, out double wholeError);
			error += wholeError + (exponent * LN2_B) + (exponent * LN2_C);
			high = whole;
		}

		high = DoubleDouble.TwoSum(high, error, out low);
		return high;
	}
}
