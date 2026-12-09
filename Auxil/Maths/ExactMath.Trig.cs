using System.Globalization;
using System.Numerics;

namespace Auxil.Maths;

public static partial class ExactMath
{
	private const double TWO_OVER_PI = 0.6366197723675814;
	private const double PIO2_0 = 1.5707963267948966;
	private const double PIO2_1 = 6.123233995736766e-17;
	private const double PIO2_2 = -1.4973849048591698e-33;
	private const double PIO2_3 = 5.562271104316826e-50;
	private const double QUARTER_TURN = 0.7853981633974483;
	private const double TINY_ANGLE = 7.450580596923828e-9;
	private const double HUGE_ANGLE = 1e15;
	private const int TWO_OVER_PI_BITS = 1200;
	private const int FRACTION_BITS = 120;

	private static readonly BigInteger TwoOverPi = BigInteger.Parse(
		"0a2f9836e4e441529fc2757d1f534ddc0db6295993c439041fe5163abdebbc561b7246e3a424dd2e006492eea09d1921cfe1deb1cb129a73ee88235f52ebb4484e99c7026b45f7e413991d639835339f49c845f8bbdf9283b1ff897ffde05980fef2f118b5a0a6d1f6d367ecf27cb09b74f463f669e5fea2d7527bac7ebe5f17b3d0739f78a5292ea6bfb5fb11f8d5d0856033046fc7b",
		NumberStyles.HexNumber,
		CultureInfo.InvariantCulture
	);

	private static readonly double[] SinSeries =
	[
		-0.16666666666666666,
		0.008333333333333333,
		-0.0001984126984126984,
		2.7557319223985893e-06,
		-2.505210838544172e-08,
		1.6059043836821613e-10,
		-7.647163731819816e-13,
		2.8114572543455206e-15,
		-8.22063524662433e-18,
		1.9572941063391263e-20,
		-3.868170170630684e-23,
	];

	private static readonly double[] CosSeries =
	[
		0.041666666666666664,
		-0.001388888888888889,
		2.48015873015873e-05,
		-2.755731922398589e-07,
		2.08767569878681e-09,
		-1.1470745597729725e-11,
		4.779477332387385e-14,
		-1.5619206968586225e-16,
		4.110317623312165e-19,
	];

	/// <summary>
	/// The sine of <paramref name="x" /> in radians. Accurate to about 1 ulp for every finite argument,
	/// including huge ones (arguments above about 1e15 use a slower exact reduction with a stored 1200-bit 2/π),
	/// and identical on every machine.
	/// </summary>
	/// <param name="x">The angle in radians. NaN and infinities give NaN. <c>Sin(-0)</c> is <c>-0</c>.</param>
	public static double Sin(double x)
	{
		if (!IsFinite(x))
		{
			return double.NaN;
		}

		if (Math.Abs(x) < TINY_ANGLE)
		{
			return x;
		}

		int quadrant = ReduceAngle(x, out double high, out double low);

		return quadrant switch
		{
			0 => SinKernel(high, low, out _),
			1 => CosKernel(high, low, out _),
			2 => -SinKernel(high, low, out _),
			_ => -CosKernel(high, low, out _),
		};
	}

	/// <inheritdoc cref="Sin(double)" />
	public static float Sin(float x) => (float)Sin((double)x);

	/// <summary>
	/// The cosine of <paramref name="x" /> in radians. Accurate to about 1 ulp for every finite argument,
	/// including huge ones (arguments above about 1e15 use a slower exact reduction), identical on every machine.
	/// </summary>
	/// <param name="x">The angle in radians. NaN and infinities give NaN.</param>
	public static double Cos(double x)
	{
		if (!IsFinite(x))
		{
			return double.NaN;
		}

		if (Math.Abs(x) < TINY_ANGLE)
		{
			return 1.0;
		}

		int quadrant = ReduceAngle(x, out double high, out double low);

		return quadrant switch
		{
			0 => CosKernel(high, low, out _),
			1 => -SinKernel(high, low, out _),
			2 => -CosKernel(high, low, out _),
			_ => SinKernel(high, low, out _),
		};
	}

	/// <inheritdoc cref="Cos(double)" />
	public static float Cos(float x) => (float)Cos((double)x);

	/// <summary>
	/// The tangent of <paramref name="x" /> in radians. Accurate to about 2 ulp for every finite argument,
	/// including huge ones (arguments above about 1e15 use a slower exact reduction), identical on every machine.
	/// </summary>
	/// <param name="x">The angle in radians. NaN and infinities give NaN. <c>Tan(-0)</c> is <c>-0</c>.</param>
	public static double Tan(double x)
	{
		if (!IsFinite(x))
		{
			return double.NaN;
		}

		if (Math.Abs(x) < TINY_ANGLE)
		{
			return x;
		}

		int quadrant = ReduceAngle(x, out double high, out double low);
		double sine = SinKernel(high, low, out double sineLow);
		double cosine = CosKernel(high, low, out double cosineLow);
		return (quadrant & 1) == 0
			? Divide(sine, sineLow, cosine, cosineLow)
			: Divide(-cosine, -cosineLow, sine, sineLow);
	}

	/// <inheritdoc cref="Tan(double)" />
	public static float Tan(float x) => (float)Tan((double)x);

	private static bool IsFinite(double x) => !double.IsNaN(x) && !double.IsInfinity(x);

	private static double Divide(
		double numerator,
		double numeratorLow,
		double denominator,
		double denominatorLow
	)
	{
		double quotient = numerator / denominator;
		double product = DoubleDouble.TwoProduct(quotient, denominator, out double productError);
		double remainder =
			(((numerator - product) - productError) + numeratorLow) - (quotient * denominatorLow);
		return quotient + (remainder / denominator);
	}

	private static double SinKernel(double high, double low, out double error)
	{
		double square = high * high;
		double cosine = 1.0 - (square * (0.5 - (square * (1.0 / 24.0))));
		double correction = (high * square * Polynomial(SinSeries, square)) + (low * cosine);
		return DoubleDouble.TwoSum(high, correction, out error);
	}

	private static double CosKernel(double high, double low, out double error)
	{
		double square = DoubleDouble.TwoProduct(high, high, out double squareError);
		squareError += 2.0 * high * low;
		double tail = square * square * Polynomial(CosSeries, square);
		double remainder = DoubleDouble.TwoSum(1.0, -(square * 0.5), out double remainderError);
		remainderError += tail - (squareError * 0.5);
		return DoubleDouble.FastTwoSum(remainder, remainderError, out error);
	}

	private static int ReduceAngle(double x, out double high, out double low)
	{
		double size = Math.Abs(x);

		if (size <= QUARTER_TURN)
		{
			high = x;
			low = 0.0;
			return 0;
		}

		return size < HUGE_ANGLE
			? ReduceByParts(x, out high, out low)
			: ReduceHuge(x, out high, out low);
	}

	private static int ReduceByParts(double x, out double high, out double low)
	{
		double turns = Math.Floor((x * TWO_OVER_PI) + 0.5);
		double rest = 0.0;
		high = x;
		SubtractProduct(ref high, ref rest, turns, PIO2_0);
		SubtractProduct(ref high, ref rest, turns, PIO2_1);
		SubtractProduct(ref high, ref rest, turns, PIO2_2);
		SubtractProduct(ref high, ref rest, turns, PIO2_3);
		high = DoubleDouble.FastTwoSum(high, rest, out low);
		return (int)((long)turns & 3);
	}

	private static void SubtractProduct(ref double high, ref double rest, double turns, double part)
	{
		double product = DoubleDouble.TwoProduct(turns, part, out double productError);
		high = DoubleDouble.TwoSum(high, -product, out double firstError);
		high = DoubleDouble.TwoSum(high, -productError, out double secondError);
		rest += firstError + secondError;
	}

	private static int ReduceHuge(double x, out double high, out double low)
	{
		long bits = BitConverter.DoubleToInt64Bits(Math.Abs(x));
		BigInteger mantissa = (bits & MANTISSA_MASK) | (1L << 52);
		int exponent = (int)((bits >> 52) & 0x7FF) - 1075;
		BigInteger scaled = (mantissa * TwoOverPi) << exponent;
		BigInteger fraction =
			(scaled & ((BigInteger.One << TWO_OVER_PI_BITS) - 1))
			>> (TWO_OVER_PI_BITS - FRACTION_BITS);
		int quadrant = (int)((scaled >> TWO_OVER_PI_BITS) & 3);
		BigInteger half = BigInteger.One << (FRACTION_BITS - 1);

		if (fraction >= half)
		{
			quadrant = (quadrant + 1) & 3;
			fraction -= BigInteger.One << FRACTION_BITS;
		}

		bool negative = fraction.Sign < 0;
		double fractionHigh = BigToDouble(BigInteger.Abs(fraction), out double fractionLow);
		double product = DoubleDouble.TwoProduct(fractionHigh, PIO2_0, out double error);
		error += (fractionHigh * PIO2_1) + (fractionLow * PIO2_0);
		high = DoubleDouble.FastTwoSum(product, error, out low);

		if (negative)
		{
			high = -high;
			low = -low;
		}

		if (x < 0.0)
		{
			high = -high;
			low = -low;
			quadrant = (4 - quadrant) & 3;
		}

		return quadrant;
	}

	private static double BigToDouble(BigInteger value, out double low)
	{
		int length = (int)value.GetBitLength();
		int shift = Math.Max(0, length - 53);
		BigInteger top = value >> shift;
		BigInteger rest = value - (top << shift);
		int restLength = (int)rest.GetBitLength();
		int restShift = Math.Max(0, restLength - 53);
		double unit = PowerOfTwo(-FRACTION_BITS + shift);
		low = (long)(rest >> restShift) * PowerOfTwo(-FRACTION_BITS + restShift);
		return (long)top * unit;
	}
}
