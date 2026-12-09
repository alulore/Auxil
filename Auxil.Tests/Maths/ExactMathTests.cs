using Auxil.Maths;

namespace Auxil.Tests.Maths;

/// <summary>Accuracy against Math.*, golden values, special values and exact cases for ExactMath.</summary>
public sealed class ExactMathTests
{
	private const int SAMPLES = 1_000_000;
	private const double MAX_RELATIVE_ERROR = 4e-16;

	[Fact]
	public void Exp_IsWithinTwoUlpOfMathExp() =>
		WorstRelativeError(ExactMath.Exp, Math.Exp, -700, 700).ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Fact]
	public void Exp_IsWithinTwoUlpOfMathExpAroundZero() =>
		WorstRelativeError(ExactMath.Exp, Math.Exp, -2, 2).ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Fact]
	public void Exp2_IsWithinTwoUlpOfMathExp2() =>
		WorstRelativeError(ExactMath.Exp2, double.Exp2, -1000, 1000)
			.ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Fact]
	public void Log_IsWithinTwoUlpOfMathLog() =>
		WorstRelativeError(ExactMath.Log, Math.Log, ScaledSample(-300, 300))
			.ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Fact]
	public void Log_IsWithinTwoUlpOfMathLogAroundOne() =>
		WorstRelativeError(ExactMath.Log, Math.Log, 0.5, 2).ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Fact]
	public void Log2_IsWithinTwoUlpOfMathLog2() =>
		WorstRelativeError(ExactMath.Log2, Math.Log2, ScaledSample(-300, 300))
			.ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Fact]
	public void Sin_IsWithinTwoUlpOfMathSin() =>
		WorstRelativeError(ExactMath.Sin, Math.Sin, -1e6, 1e6).ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Fact]
	public void Cos_IsWithinTwoUlpOfMathCos() =>
		WorstRelativeError(ExactMath.Cos, Math.Cos, -1e6, 1e6).ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Fact]
	public void Tan_IsWithinTwoUlpOfMathTan() =>
		WorstRelativeError(ExactMath.Tan, Math.Tan, -1e6, 1e6).ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Fact]
	public void Atan_IsWithinTwoUlpOfMathAtan() =>
		WorstRelativeError(ExactMath.Atan, Math.Atan, -1000, 1000)
			.ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Fact]
	public void Atan_IsWithinTwoUlpOfMathAtanAcrossScales() =>
		WorstRelativeError(ExactMath.Atan, Math.Atan, SignedScaledSample(-60, 60))
			.ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Fact]
	public void Atan2_IsWithinTwoUlpOfMathAtan2() =>
		WorstRelativeError2(ExactMath.Atan2, Math.Atan2, -100, 100, -100, 100)
			.ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Fact]
	public void Pow_IsWithinTwoUlpOfMathPow() =>
		WorstRelativeError2(ExactMath.Pow, Math.Pow, 0.01, 100, -30, 30)
			.ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Fact]
	public void Pow_IsWithinTwoUlpOfMathPowForNegativeBasesAndWholeExponents() =>
		WorstRelativeError2(ExactMath.Pow, Math.Pow, -50, -0.01, -15.4, 15.4, true)
			.ShouldBeLessThan(MAX_RELATIVE_ERROR);

	[Theory]
	[InlineData(1.0, 2.718281828459045)]
	[InlineData(-1.0, 0.36787944117144233)]
	[InlineData(10.0, 22026.465794806718)]
	[InlineData(0.5, 1.6487212707001282)]
	[InlineData(700.0, 1.0142320547350045e+304)]
	public void Exp_GoldenValues(double x, double expected) => ExactMath.Exp(x).ShouldBe(expected);

	[Theory]
	[InlineData(0.5, 1.4142135623730951)]
	[InlineData(-3.5, 0.08838834764831845)]
	[InlineData(100.0, 1.2676506002282294e+30)]
	public void Exp2_GoldenValues(double x, double expected) =>
		ExactMath.Exp2(x).ShouldBe(expected);

	[Theory]
	[InlineData(2.0, 0.6931471805599453)]
	[InlineData(10.0, 2.302585092994046)]
	[InlineData(0.5, -0.6931471805599453)]
	[InlineData(1e300, 690.7755278982137)]
	public void Log_GoldenValues(double x, double expected) => ExactMath.Log(x).ShouldBe(expected);

	[Theory]
	[InlineData(10.0, 3.321928094887362)]
	[InlineData(0.3, -1.7369655941662063)]
	public void Log2_GoldenValues(double x, double expected) =>
		ExactMath.Log2(x).ShouldBe(expected);

	[Theory]
	[InlineData(1.0, 0.8414709848078965, 0.5403023058681398, 1.5574077246549023)]
	[InlineData(100.0, -0.5063656411097588, 0.8623188722876839, -0.5872139151569291)]
	[InlineData(1e22, -0.8522008497671888, 0.523214785395139, -1.628778225606899)]
	public void Trigonometry_GoldenValues(double x, double sine, double cosine, double tangent)
	{
		ExactMath.Sin(x).ShouldBe(sine);
		ExactMath.Cos(x).ShouldBe(cosine);
		ExactMath.Tan(x).ShouldBe(tangent, Math.Abs(tangent) * 4e-16);
	}

	[Theory]
	[InlineData(1.0, 0.7853981633974483)]
	[InlineData(0.5, 0.4636476090008061)]
	[InlineData(100.0, 1.5607966601082315)]
	[InlineData(-100.0, -1.5607966601082315)]
	public void Atan_GoldenValues(double x, double expected) =>
		ExactMath.Atan(x).ShouldBe(expected);

	[Theory]
	[InlineData(1.0, 2.0, 0.4636476090008061)]
	[InlineData(1.0, -1.0, 2.356194490192345)]
	[InlineData(-3.0, -4.0, -2.498091544796509)]
	public void Atan2_GoldenValues(double y, double x, double expected) =>
		ExactMath.Atan2(y, x).ShouldBe(expected);

	[Theory]
	[InlineData(2.0, 0.5, 1.4142135623730951)]
	[InlineData(10.0, -2.5, 0.0031622776601683794)]
	[InlineData(1.5, 40.0, 11057332.320940012)]
	[InlineData(7.0, -11.0, 5.057333106630622e-10)]
	public void Pow_GoldenValues(double x, double y, double expected) =>
		ExactMath.Pow(x, y).ShouldBe(expected);

	[Theory]
	[InlineData(1e9)]
	[InlineData(1e10)]
	[InlineData(-1e10)]
	[InlineData(5e12)]
	[InlineData(999999999999999.0)]
	[InlineData(1000000000000001.0)]
	[InlineData(123456789012345.0)]
	[InlineData(1e22)]
	[InlineData(1e100)]
	[InlineData(-1e100)]
	[InlineData(1e300)]
	[InlineData(1.7976931348623157e308)]
	public void SinAndCos_HoldTheirAccuracyForHugeAngles(double x)
	{
		ExactMath.Sin(x).ShouldBe(Math.Sin(x), Math.Abs(Math.Sin(x)) * MAX_RELATIVE_ERROR);
		ExactMath.Cos(x).ShouldBe(Math.Cos(x), Math.Abs(Math.Cos(x)) * MAX_RELATIVE_ERROR);
	}

	[Fact]
	public void Tan_NearAQuarterTurn_IsAccurate()
	{
		ExactMath.Tan(Math.PI / 2).ShouldBe(Math.Tan(Math.PI / 2), 1e-15 * 1.6e16);
		ExactMath.Tan(Math.PI / 4).ShouldBe(Math.Tan(Math.PI / 4), 4e-16);
	}

	[Theory]
	[InlineData(2.0, 10.0, 1024.0)]
	[InlineData(10.0, 15.0, 1e15)]
	[InlineData(10.0, 2.0, 100.0)]
	[InlineData(3.0, 4.0, 81.0)]
	[InlineData(-2.0, 3.0, -8.0)]
	[InlineData(-2.0, 4.0, 16.0)]
	[InlineData(2.0, -3.0, 0.125)]
	[InlineData(4.0, 0.5, 2.0)]
	[InlineData(0.5, 3.0, 0.125)]
	[InlineData(2.0, 1023.0, 8.98846567431158e307)]
	public void Pow_IsExactWhenTheResultCanBe(double x, double y, double expected) =>
		ExactMath.Pow(x, y).ShouldBe(expected);

	[Theory]
	[InlineData(-1074.0)]
	[InlineData(-3.0)]
	[InlineData(0.0)]
	[InlineData(1.0)]
	[InlineData(10.0)]
	[InlineData(1023.0)]
	public void Exp2_AndLog2_AreExactForWholeNumbers(double n)
	{
		ExactMath.Exp2(n).ShouldBe(double.Exp2(n));
		ExactMath.Log2(double.Exp2(n)).ShouldBe(n);
	}

	[Fact]
	public void Exp_OfZero_IsExactlyOne()
	{
		ExactMath.Exp(0.0).ShouldBe(1.0);
		ExactMath.Log(1.0).ShouldBe(0.0);
		ExactMath.Cos(0.0).ShouldBe(1.0);
	}

	[Fact]
	public void Exp_HandlesSpecialValues()
	{
		ExactMath.Exp(double.NaN).ShouldBe(double.NaN);
		ExactMath.Exp(double.PositiveInfinity).ShouldBe(double.PositiveInfinity);
		ExactMath.Exp(double.NegativeInfinity).ShouldBe(0.0);
		ExactMath.Exp(710.0).ShouldBe(double.PositiveInfinity);
		ExactMath.Exp(-746.0).ShouldBe(0.0);
		ExactMath.Exp(-744.0).ShouldBe(Math.Exp(-744.0));
		ExactMath.Exp(709.78).ShouldBe(Math.Exp(709.78), 1e-16 * Math.Exp(709.78) * 4);
	}

	[Fact]
	public void Exp2_HandlesSpecialValues()
	{
		ExactMath.Exp2(double.NaN).ShouldBe(double.NaN);
		ExactMath.Exp2(double.PositiveInfinity).ShouldBe(double.PositiveInfinity);
		ExactMath.Exp2(double.NegativeInfinity).ShouldBe(0.0);
		ExactMath.Exp2(1024.0).ShouldBe(double.PositiveInfinity);
		ExactMath.Exp2(-1100.0).ShouldBe(0.0);
		ExactMath.Exp2(-1074.0).ShouldBe(double.Epsilon);
	}

	[Fact]
	public void Log_HandlesSpecialValues()
	{
		ExactMath.Log(double.NaN).ShouldBe(double.NaN);
		ExactMath.Log(-1.0).ShouldBe(double.NaN);
		ExactMath.Log(double.NegativeInfinity).ShouldBe(double.NaN);
		ExactMath.Log(0.0).ShouldBe(double.NegativeInfinity);
		ExactMath.Log(-0.0).ShouldBe(double.NegativeInfinity);
		ExactMath.Log(double.PositiveInfinity).ShouldBe(double.PositiveInfinity);
		ExactMath.Log(double.Epsilon).ShouldBe(Math.Log(double.Epsilon), 1e-13);
		ExactMath.Log2(double.Epsilon).ShouldBe(-1074.0);
		ExactMath.Log2(-2.0).ShouldBe(double.NaN);
		ExactMath.Log2(0.0).ShouldBe(double.NegativeInfinity);
	}

	[Fact]
	public void Trigonometry_HandlesSpecialValues()
	{
		ExactMath.Sin(double.NaN).ShouldBe(double.NaN);
		ExactMath.Cos(double.PositiveInfinity).ShouldBe(double.NaN);
		ExactMath.Tan(double.NegativeInfinity).ShouldBe(double.NaN);
		double.IsNegative(ExactMath.Sin(-0.0)).ShouldBeTrue();
		double.IsNegative(ExactMath.Tan(-0.0)).ShouldBeTrue();
		double.IsNegative(ExactMath.Sin(0.0)).ShouldBeFalse();
		ExactMath.Sin(1e-300).ShouldBe(1e-300);
	}

	[Fact]
	public void Atan_HandlesSpecialValues()
	{
		ExactMath.Atan(double.NaN).ShouldBe(double.NaN);
		ExactMath.Atan(double.PositiveInfinity).ShouldBe(Math.PI / 2);
		ExactMath.Atan(double.NegativeInfinity).ShouldBe(-Math.PI / 2);
		double.IsNegative(ExactMath.Atan(-0.0)).ShouldBeTrue();
		ExactMath.Atan(1e-200).ShouldBe(1e-200);
		ExactMath.Atan(1e200).ShouldBe(Math.PI / 2);
	}

	[Fact]
	public void Atan2_FollowsMathAtan2ForSignedZerosInfinitiesAndNaN() =>
		AssertAtan2MatchesMath(
			(0.0, 1.0),
			(-0.0, 1.0),
			(0.0, -1.0),
			(-0.0, -1.0),
			(0.0, 0.0),
			(-0.0, 0.0),
			(0.0, -0.0),
			(-0.0, -0.0),
			(1.0, 0.0),
			(-1.0, -0.0),
			(double.PositiveInfinity, 1.0),
			(double.NegativeInfinity, -1.0),
			(1.0, double.PositiveInfinity),
			(-1.0, double.PositiveInfinity),
			(1.0, double.NegativeInfinity),
			(-1.0, double.NegativeInfinity),
			(double.PositiveInfinity, double.PositiveInfinity),
			(double.NegativeInfinity, double.PositiveInfinity),
			(double.PositiveInfinity, double.NegativeInfinity),
			(double.NegativeInfinity, double.NegativeInfinity),
			(double.NaN, 1.0),
			(1.0, double.NaN)
		);

	[Fact]
	public void Pow_FollowsMathPowForZerosInfinitiesAndNaN() =>
		AssertPowMatchesMath(
			(0.0, 3.0),
			(-0.0, 3.0),
			(0.0, 2.0),
			(-0.0, 2.0),
			(0.0, -3.0),
			(-0.0, -3.0),
			(0.0, -2.0),
			(-0.0, -2.0),
			(0.0, double.PositiveInfinity),
			(0.0, double.NegativeInfinity),
			(double.PositiveInfinity, 2.0),
			(double.PositiveInfinity, -2.0),
			(double.NegativeInfinity, 3.0),
			(double.NegativeInfinity, -3.0),
			(double.NegativeInfinity, 2.0),
			(double.NegativeInfinity, -2.0),
			(1.0, double.NaN),
			(double.NaN, 0.0),
			(double.NaN, 1.0),
			(-1.0, double.PositiveInfinity),
			(-1.0, double.NegativeInfinity),
			(0.5, double.PositiveInfinity),
			(0.5, double.NegativeInfinity),
			(2.0, double.PositiveInfinity),
			(2.0, double.NegativeInfinity),
			(double.NaN, double.NaN)
		);

	[Fact]
	public void Pow_FollowsMathPowForNegativeBasesAndHugeResults() =>
		AssertPowMatchesMath(
			(-2.0, 0.5),
			(-2.0, 3.0),
			(-2.0, 1e300),
			(-1.0, 1.7976931348623157e308),
			(-1.0, 3.0),
			(1e-300, 1e300),
			(1e300, 1e300),
			(2.0, 1100.0),
			(2.0, -1100.0),
			(-2.0, 1101.0),
			(-2.0, -1101.0),
			(-2.0, 1023.0),
			(2.0, -1074.0),
			(2.0, -1075.0)
		);

	[Fact]
	public void FloatOverloads_RoundTheDoubleResultOnce()
	{
		ExactMath.Exp(1f).ShouldBe(MathF.E);
		ExactMath.Exp2(0.5f).ShouldBe((float)Math.Sqrt(2.0));
		ExactMath.Log(2f).ShouldBe((float)Math.Log(2.0));
		ExactMath.Log2(8f).ShouldBe(3f);
		ExactMath.Sin(1f).ShouldBe((float)ExactMath.Sin(1.0));
		ExactMath.Cos(1f).ShouldBe((float)ExactMath.Cos(1.0));
		ExactMath.Tan(1f).ShouldBe((float)ExactMath.Tan(1.0));
		ExactMath.Atan(1f).ShouldBe(MathF.PI / 4);
		ExactMath.Atan2(1f, -1f).ShouldBe(3 * MathF.PI / 4);
		ExactMath.Pow(2f, 10f).ShouldBe(1024f);
		ExactMath.Sqrt(2f).ShouldBe(MathF.Sqrt(2f));
		ExactMath.Sqrt(2.0).ShouldBe(Math.Sqrt(2.0));
	}

	private static void AssertAtan2MatchesMath(params (double Y, double X)[] pairs)
	{
		foreach ((double y, double x) in pairs)
		{
			SpecialBits(ExactMath.Atan2(y, x))
				.ShouldBe(SpecialBits(Math.Atan2(y, x)), $"Atan2({y}, {x})");
		}
	}

	private static void AssertPowMatchesMath(params (double X, double Y)[] pairs)
	{
		foreach ((double x, double y) in pairs)
		{
			SpecialBits(ExactMath.Pow(x, y))
				.ShouldBe(SpecialBits(Math.Pow(x, y)), $"Pow({x}, {y})");
		}
	}

	private static long SpecialBits(double value) =>
		double.IsNaN(value) ? long.MinValue : BitConverter.DoubleToInt64Bits(value);

	private static IEnumerable<double> ScaledSample(int minExponent, int maxExponent)
	{
		ulong state = 0x9E3779B97F4A7C15;

		for (int i = 0; i < SAMPLES; i++)
		{
			double exponent = Math.Floor(
				minExponent + ((maxExponent - minExponent) * NextUnit(ref state))
			);
			yield return (1.0 + NextUnit(ref state)) * Math.ScaleB(1.0, (int)exponent);
		}
	}

	private static IEnumerable<double> SignedScaledSample(int minExponent, int maxExponent)
	{
		foreach (double value in ScaledSample(minExponent, maxExponent))
		{
			yield return BitConverter.DoubleToInt64Bits(value) % 2 == 0 ? value : -value;
		}
	}

	private static double WorstRelativeError(
		Func<double, double> exact,
		Func<double, double> reference,
		double min,
		double max
	)
	{
		ulong state = 0xD1B54A32D192ED03;
		return WorstRelativeError(
			exact,
			reference,
			Enumerable.Range(0, SAMPLES).Select(_ => min + ((max - min) * NextUnit(ref state)))
		);
	}

	private static double WorstRelativeError(
		Func<double, double> exact,
		Func<double, double> reference,
		IEnumerable<double> inputs
	)
	{
		double worst = 0.0;

		foreach (double x in inputs)
		{
			double expected = reference(x);

			if (double.IsFinite(expected) && Math.Abs(expected) > 1e-290)
			{
				worst = Math.Max(worst, Math.Abs(exact(x) - expected) / Math.Abs(expected));
			}
		}

		return worst;
	}

	private static double WorstRelativeError2(
		Func<double, double, double> exact,
		Func<double, double, double> reference,
		double firstMin,
		double firstMax,
		double secondMin,
		double secondMax,
		bool wholeSecond = false
	)
	{
		ulong state = 0x2545F4914F6CDD1D;
		double worst = 0.0;

		for (int i = 0; i < SAMPLES; i++)
		{
			double first = firstMin + ((firstMax - firstMin) * NextUnit(ref state));
			double second = secondMin + ((secondMax - secondMin) * NextUnit(ref state));
			second = wholeSecond ? Math.Round(second) : second;
			double expected = reference(first, second);

			if (double.IsFinite(expected) && Math.Abs(expected) > 1e-290)
			{
				worst = Math.Max(
					worst,
					Math.Abs(exact(first, second) - expected) / Math.Abs(expected)
				);
			}
		}

		return worst;
	}

	private static double NextUnit(ref ulong state)
	{
		unchecked
		{
			state += 0x9E3779B97F4A7C15;
			ulong z = state;
			z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
			z = (z ^ (z >> 27)) * 0x94D049BB133111EB;
			z ^= z >> 31;
			return (z >> 11) * (1.0 / 9007199254740992.0);
		}
	}
}
