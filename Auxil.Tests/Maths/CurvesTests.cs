using Auxil.Maths;

namespace Auxil.Tests.Maths;

/// <summary>InverseLerp, Remap, RemapClamped, SmoothStep and SmootherStep.</summary>
public sealed class CurvesTests
{
	[Theory]
	[InlineData(0.0, 10.0, 5.0, 0.5)]
	[InlineData(10.0, 20.0, 15.0, 0.5)]
	[InlineData(0.0, 10.0, 0.0, 0.0)]
	[InlineData(0.0, 10.0, 10.0, 1.0)]
	[InlineData(0.0, 10.0, 15.0, 1.5)]
	[InlineData(0.0, 10.0, -5.0, -0.5)]
	[InlineData(10.0, 0.0, 2.5, 0.75)]
	public void InverseLerp_PlacesTheValueBetweenTheEnds(
		double a,
		double b,
		double value,
		double expected
	) => Curves.InverseLerp(a, b, value).ShouldBe(expected);

	[Fact]
	public void InverseLerp_GivesZeroWhenTheEndsAreEqual() =>
		Curves.InverseLerp(3.0, 3.0, 7.0).ShouldBe(0.0);

	[Fact]
	public void InverseLerp_UndoesLerp() =>
		Curves.InverseLerp(2.0, 6.0, double.Lerp(2.0, 6.0, 0.25)).ShouldBe(0.25);

	[Theory]
	[InlineData(5.0, 0.0, 10.0, 0.0, 100.0, 50.0)]
	[InlineData(15.0, 0.0, 10.0, 0.0, 100.0, 150.0)]
	[InlineData(-5.0, 0.0, 10.0, 0.0, 100.0, -50.0)]
	[InlineData(0.25, 0.0, 1.0, 10.0, 20.0, 12.5)]
	[InlineData(2.0, 0.0, 4.0, 1.0, 0.0, 0.5)]
	[InlineData(3.0, 5.0, 5.0, 8.0, 9.0, 8.0)]
	public void Remap_MovesTheValueAndDoesNotClamp(
		double value,
		double fromMin,
		double fromMax,
		double toMin,
		double toMax,
		double expected
	) => Curves.Remap(value, fromMin, fromMax, toMin, toMax).ShouldBe(expected);

	[Theory]
	[InlineData(5.0, 0.0, 10.0, 0.0, 100.0, 50.0)]
	[InlineData(15.0, 0.0, 10.0, 0.0, 100.0, 100.0)]
	[InlineData(-5.0, 0.0, 10.0, 0.0, 100.0, 0.0)]
	[InlineData(10.0, 0.0, 10.0, 0.1, 0.7, 0.7)]
	[InlineData(20.0, 0.0, 10.0, 1.0, 0.0, 0.0)]
	public void RemapClamped_StopsAtTheEnds(
		double value,
		double fromMin,
		double fromMax,
		double toMin,
		double toMax,
		double expected
	) => Curves.RemapClamped(value, fromMin, fromMax, toMin, toMax).ShouldBe(expected);

	[Theory]
	[InlineData(0.0, 0.0)]
	[InlineData(0.25, 0.15625)]
	[InlineData(0.5, 0.5)]
	[InlineData(0.75, 0.84375)]
	[InlineData(1.0, 1.0)]
	[InlineData(-1.0, 0.0)]
	[InlineData(2.0, 1.0)]
	public void SmoothStep_FollowsThreeTSquaredMinusTwoTCubed(double x, double expected) =>
		Curves.SmoothStep(0.0, 1.0, x).ShouldBe(expected);

	[Theory]
	[InlineData(0.0, 0.0)]
	[InlineData(0.25, 0.103515625)]
	[InlineData(0.5, 0.5)]
	[InlineData(0.75, 0.896484375)]
	[InlineData(1.0, 1.0)]
	[InlineData(-1.0, 0.0)]
	[InlineData(2.0, 1.0)]
	public void SmootherStep_FollowsPerlinsPolynomial(double x, double expected) =>
		Curves.SmootherStep(0.0, 1.0, x).ShouldBe(expected);

	[Fact]
	public void SmoothStep_UsesTheGivenEdges()
	{
		Curves.SmoothStep(10.0, 20.0, 15.0).ShouldBe(0.5);
		Curves.SmoothStep(10.0, 20.0, 10.0).ShouldBe(0.0);
		Curves.SmoothStep(10.0, 20.0, 25.0).ShouldBe(1.0);
		Curves.SmoothStep(20.0, 10.0, 17.5).ShouldBe(0.15625);
		Curves.SmootherStep(10.0, 20.0, 15.0).ShouldBe(0.5);
	}

	[Fact]
	public void SmoothStep_WithEqualEdgesIsAHardStep()
	{
		Curves.SmoothStep(5.0, 5.0, 4.9).ShouldBe(0.0);
		Curves.SmoothStep(5.0, 5.0, 5.0).ShouldBe(1.0);
		Curves.SmootherStep(5.0, 5.0, 6.0).ShouldBe(1.0);
	}

	[Fact]
	public void FloatOverloads_AgreeWithDouble()
	{
		Curves.InverseLerp(0f, 10f, 5f).ShouldBe(0.5f);
		Curves.Remap(5f, 0f, 10f, 0f, 100f).ShouldBe(50f);
		Curves.RemapClamped(15f, 0f, 10f, 0f, 100f).ShouldBe(100f);
		Curves.SmoothStep(0f, 1f, 0.5f).ShouldBe(0.5f);
		Curves.SmootherStep(0f, 1f, 0.25f).ShouldBe(0.103515625f);
	}
}
