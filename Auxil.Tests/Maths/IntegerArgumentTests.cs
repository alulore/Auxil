using Auxil.Maths;

namespace Auxil.Tests.Maths;

/// <summary>
/// A plain integer argument must pick the double overload: a float overload would win overload resolution and
/// silently lose precision, so these tests keep float overloads out of Auxil.Maths.
/// </summary>
public sealed class IntegerArgumentTests
{
	[Fact]
	public void ExactMath_WithAnIntegerArgumentComputesInDouble()
	{
		BitConverter
			.DoubleToInt64Bits(ExactMath.Sin(1))
			.ShouldBe(BitConverter.DoubleToInt64Bits(ExactMath.Sin(1.0)));
		BitConverter
			.DoubleToInt64Bits(ExactMath.Exp(1))
			.ShouldBe(BitConverter.DoubleToInt64Bits(ExactMath.Exp(1.0)));
		BitConverter
			.DoubleToInt64Bits(ExactMath.Pow(2, 3))
			.ShouldBe(BitConverter.DoubleToInt64Bits(ExactMath.Pow(2.0, 3.0)));
	}

	[Fact]
	public void Ease_WithAnIntegerArgumentComputesInDouble() =>
		BitConverter
			.DoubleToInt64Bits(Ease.InOutSine(1))
			.ShouldBe(BitConverter.DoubleToInt64Bits(Ease.InOutSine(1.0)));

	[Fact]
	public void Fade_WithIntegerArgumentsComputesInDouble() =>
		BitConverter
			.DoubleToInt64Bits(Fade.Toward(0, 10, 3, 1))
			.ShouldBe(BitConverter.DoubleToInt64Bits(Fade.Toward(0.0, 10.0, 3.0, 1.0)));

	[Fact]
	public void CurveAndScoreCurve_WithAnIntegerArgumentComputeInDouble()
	{
		Curve curve = new(CurveShape.Smooth, (0.0, 0.0), (3.0, 1.0));
		BitConverter
			.DoubleToInt64Bits(curve.At(1))
			.ShouldBe(BitConverter.DoubleToInt64Bits(curve.At(1.0)));
		BitConverter
			.DoubleToInt64Bits(ScoreCurve.Logistic().At(1))
			.ShouldBe(BitConverter.DoubleToInt64Bits(ScoreCurve.Logistic().At(1.0)));
	}

	[Fact]
	public void Curves_WithIntegerArgumentsComputeInDouble() =>
		BitConverter
			.DoubleToInt64Bits(Curves.SmoothStep(0, 3, 1))
			.ShouldBe(BitConverter.DoubleToInt64Bits(Curves.SmoothStep(0.0, 3.0, 1.0)));
}
