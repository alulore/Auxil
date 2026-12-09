namespace Auxil.Maths;

public static partial class ExactMath
{
	private const double PI_0 = 3.141592653589793;
	private const double PI_1 = 1.2246467991473532e-16;
	private const double THREE_QUARTER_PI = 2.356194490192345;
	private const double SMALL_ARCTAN_INPUT = 0.0625;

	private static readonly double[] AtanSeries =
	[
		-0.3333333333333333,
		0.2,
		-0.14285714285714285,
		0.1111111111111111,
		-0.09090909090909091,
		0.07692307692307693,
		-0.06666666666666667,
		0.058823529411764705,
	];

	private static readonly double[] AtanTableHigh =
	[
		0.12435499454676144,
		0.24497866312686414,
		0.35877067027057225,
		0.4636476090008061,
		0.5585993153435624,
		0.6435011087932844,
		0.7188299996216245,
		0.7853981633974483,
	];

	private static readonly double[] AtanTableLow =
	[
		-3.1253241424539383e-18,
		1.0698755618734451e-17,
		-2.4623815582638635e-17,
		2.2698777452961687e-17,
		-5.4556305485916264e-18,
		1.5834785051444286e-17,
		-2.1478388444456983e-17,
		3.061616997868383e-17,
	];

	/// <summary>
	/// The arctangent of <paramref name="x" />, an angle in radians from -π/2 to π/2. Accurate to about 1 ulp
	/// and identical on every machine.
	/// </summary>
	/// <param name="x">The tangent. NaN gives NaN, <c>±∞</c> gives <c>±π/2</c>, <c>Atan(-0)</c> is <c>-0</c>.</param>
	public static double Atan(double x)
	{
		if (double.IsNaN(x) || x == 0.0)
		{
			return x;
		}

		double size = Math.Abs(x);
		double result;

		if (size > 1.0)
		{
			double high = ArctanOfUnit(1.0 / size, out double low);
			double difference = DoubleDouble.TwoSum(PIO2_0, -high, out double error);
			result = difference + (error + (PIO2_1 - low));
		}
		else
		{
			double high = ArctanOfUnit(size, out double low);
			result = high + low;
		}

		return Math.CopySign(result, x);
	}

	/// <inheritdoc cref="Atan(double)" />
	public static float Atan(float x) => (float)Atan((double)x);

	/// <summary>
	/// The angle in radians, from -π to π, between the positive x axis and the point
	/// (<paramref name="x" />, <paramref name="y" />). Accurate to about 1 ulp and identical on every machine.
	/// Signed zeros and infinities follow <c>Math.Atan2</c>: <c>Atan2(+0, -1)</c> is π, <c>Atan2(-0, -1)</c> is -π.
	/// </summary>
	/// <param name="y">The y coordinate.</param>
	/// <param name="x">The x coordinate.</param>
	public static double Atan2(double y, double x)
	{
		if (double.IsNaN(x) || double.IsNaN(y))
		{
			return double.NaN;
		}

		if (y == 0.0)
		{
			return double.IsNegative(x) ? Math.CopySign(PI_0, y) : y;
		}

		if (x == 0.0)
		{
			return Math.CopySign(PIO2_0, y);
		}

		if (double.IsInfinity(y) || double.IsInfinity(x))
		{
			return Atan2OfInfinity(y, x);
		}

		double sizeX = Math.Abs(x);
		double sizeY = Math.Abs(y);
		bool steep = sizeY > sizeX;
		double high = steep
			? ArctanOfUnit(sizeX / sizeY, out double low)
			: ArctanOfUnit(sizeY / sizeX, out low);
		double result = x > 0.0 ? FromEast(steep, high, low) : FromWest(steep, high, low);
		return Math.CopySign(result, y);
	}

	/// <inheritdoc cref="Atan2(double, double)" />
	public static float Atan2(float y, float x) => (float)Atan2((double)y, (double)x);

	private static double FromEast(bool steep, double high, double low)
	{
		if (!steep)
		{
			return high + low;
		}

		double difference = DoubleDouble.TwoSum(PIO2_0, -high, out double error);
		return difference + (error + (PIO2_1 - low));
	}

	private static double FromWest(bool steep, double high, double low)
	{
		if (steep)
		{
			double sum = DoubleDouble.TwoSum(PIO2_0, high, out double sumError);
			return sum + (sumError + (PIO2_1 + low));
		}

		double difference = DoubleDouble.TwoSum(PI_0, -high, out double error);
		return difference + (error + (PI_1 - low));
	}

	private static double Atan2OfInfinity(double y, double x)
	{
		if (double.IsInfinity(y) && double.IsInfinity(x))
		{
			return Math.CopySign(x > 0.0 ? QUARTER_TURN : THREE_QUARTER_PI, y);
		}

		if (double.IsInfinity(y))
		{
			return Math.CopySign(PIO2_0, y);
		}

		return x > 0.0 ? Math.CopySign(0.0, y) : Math.CopySign(PI_0, y);
	}

	private static double ArctanOfUnit(double a, out double low)
	{
		if (a < SMALL_ARCTAN_INPUT)
		{
			double square = a * a;
			low = 0.0;
			return a + (a * square * Polynomial(AtanSeries, square));
		}

		double step = Math.Floor((a * 8.0) + 0.5);
		double center = step * 0.125;
		double difference = a - center;
		double product = DoubleDouble.TwoProduct(a, center, out double productError);
		double denominator = DoubleDouble.TwoSum(1.0, product, out double denominatorError);
		denominatorError += productError;
		double ratio = difference / denominator;
		double check = DoubleDouble.TwoProduct(ratio, denominator, out double checkError);
		double remainder = ((difference - check) - checkError) - (ratio * denominatorError);
		double ratioLow = remainder / denominator;
		double ratioSquare = ratio * ratio;
		double correction = ratio * ratioSquare * Polynomial(AtanSeries, ratioSquare);
		int index = (int)step - 1;
		double high = DoubleDouble.TwoSum(AtanTableHigh[index], ratio, out low);
		low += AtanTableLow[index] + (ratioLow + correction);
		return high;
	}
}
