#:project ../../Auxil/Auxil.csproj

using Auxil.Maths;

const int SAMPLES = 1_000_000;
const double LIMIT = 4e-16;

Console.WriteLine($"{"function", -22} {"range", -26} {"max ulp", 8} {"max rel error", 14}  at");
Report("Exp", "[-700, 700]", -700, 700, ExactMath.Exp, Math.Exp);
Report("Exp", "[-1, 1]", -1, 1, ExactMath.Exp, Math.Exp);
Report("Exp2", "[-1000, 1000]", -1000, 1000, ExactMath.Exp2, double.Exp2);
Report("Log", "2^[-300, 300]", -300, 300, ExactMath.Log, Math.Log, true);
Report("Log", "[0.5, 2]", 0.5, 2, ExactMath.Log, Math.Log);
Report("Log2", "2^[-300, 300]", -300, 300, ExactMath.Log2, Math.Log2, true);
Report("Log2", "[0.5, 2]", 0.5, 2, ExactMath.Log2, Math.Log2);
Report("Sin", "[-1000, 1000]", -1000, 1000, ExactMath.Sin, Math.Sin);
Report("Sin", "[-1e6, 1e6]", -1e6, 1e6, ExactMath.Sin, Math.Sin);
Report("Sin", "[-1e15, 1e15]", -1e15, 1e15, ExactMath.Sin, Math.Sin);
Report("Cos", "[-1000, 1000]", -1000, 1000, ExactMath.Cos, Math.Cos);
Report("Cos", "[-1e6, 1e6]", -1e6, 1e6, ExactMath.Cos, Math.Cos);
Report("Cos", "[-1e15, 1e15]", -1e15, 1e15, ExactMath.Cos, Math.Cos);
Report("Tan", "[-1000, 1000]", -1000, 1000, ExactMath.Tan, Math.Tan);
Report("Tan", "[-1e6, 1e6]", -1e6, 1e6, ExactMath.Tan, Math.Tan);
Report("Tan", "[-1e15, 1e15]", -1e15, 1e15, ExactMath.Tan, Math.Tan);
Report("Atan", "[-1000, 1000]", -1000, 1000, ExactMath.Atan, Math.Atan);
Report("Atan", "[-2, 2]", -2, 2, ExactMath.Atan, Math.Atan);
Report("Atan", "+-2^[-60, 60]", -60, 60, ExactMath.Atan, Math.Atan, true);
Report2("Atan2", "[-100, 100]^2", -100, 100, ExactMath.Atan2, Math.Atan2);
Report2("Pow", "x [0.01,100] y [-30,30]", -30, 30, ExactMath.Pow, Math.Pow);

Console.WriteLine();
Console.WriteLine($"limit: relative error <= {LIMIT:E1} (about 2 ulp)");

static void Report(
	string name,
	string range,
	double min,
	double max,
	Func<double, double> exact,
	Func<double, double> reference,
	bool exponentRange = false
)
{
	ulong state = 0x9E3779B97F4A7C15;
	double worstUlp = 0;
	double worstRelative = 0;
	double worstInput = 0;

	for (int i = 0; i < SAMPLES; i++)
	{
		double u = Unit(ref state);
		double x = exponentRange ? ExponentSample(min, max, u, ref state) : min + ((max - min) * u);
		double a = exact(x);
		double b = reference(x);

		if (!double.IsFinite(b) || b == 0)
		{
			continue;
		}

		double ulp = UlpDistance(a, b);
		double relative = Math.Abs(a - b) / Math.Abs(b);

		if (ulp > worstUlp)
		{
			worstUlp = ulp;
			worstInput = x;
		}

		worstRelative = Math.Max(worstRelative, relative);
	}

	Console.WriteLine(
		$"{name, -22} {range, -26} {worstUlp, 8:F1} {worstRelative, 14:E2}  x={worstInput:R}{(worstRelative > LIMIT ? "   OVER LIMIT" : "")}"
	);
}

static void Report2(
	string name,
	string range,
	double min,
	double max,
	Func<double, double, double> exact,
	Func<double, double, double> reference
)
{
	ulong state = 0xD1B54A32D192ED03;
	double worstUlp = 0;
	double worstRelative = 0;
	string worst = "";

	for (int i = 0; i < SAMPLES; i++)
	{
		double first = min + ((max - min) * Unit(ref state));
		double second = min + ((max - min) * Unit(ref state));
		double x = first;
		double y = second;

		if (name == "Pow")
		{
			x = Math.Abs(first) * 100 / 30 * Unit(ref state) + 0.01;
			y = second;
		}

		double a = exact(x, y);
		double b = reference(x, y);

		if (!double.IsFinite(b) || b == 0)
		{
			continue;
		}

		double ulp = UlpDistance(a, b);
		double relative = Math.Abs(a - b) / Math.Abs(b);

		if (ulp > worstUlp)
		{
			worstUlp = ulp;
			worst = $"{x:R}, {y:R}";
		}

		worstRelative = Math.Max(worstRelative, relative);
	}

	Console.WriteLine(
		$"{name, -22} {range, -26} {worstUlp, 8:F1} {worstRelative, 14:E2}  at ({worst}){(worstRelative > LIMIT ? "   OVER LIMIT" : "")}"
	);
}

static double ExponentSample(double min, double max, double u, ref ulong state)
{
	double exponent = Math.Floor(min + ((max - min) * u));
	double mantissa = 1 + Unit(ref state);
	double value = mantissa * Math.Pow(2, exponent);
	return (Unit(ref state) < 0.5) ? value : -value;
}

static double Unit(ref ulong state)
{
	state += 0x9E3779B97F4A7C15;
	ulong z = state;
	z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
	z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
	z ^= z >> 31;
	return (z >> 11) * (1.0 / 9007199254740992.0);
}

static double UlpDistance(double a, double b)
{
	long x = BitConverter.DoubleToInt64Bits(a);
	long y = BitConverter.DoubleToInt64Bits(b);

	if (x < 0)
	{
		x = long.MinValue - x;
	}

	if (y < 0)
	{
		y = long.MinValue - y;
	}

	return Math.Abs((double)(x - y));
}
