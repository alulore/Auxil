using Auxil.Maths;

namespace Auxil.Tests.Maths;

/// <summary>InverseLerp, Remap, RemapClamped, SmoothStep and SmootherStep.</summary>
public sealed class CurvesTests
{
	[Fact]
	public void InverseLerp()
	{
		Cases.Each(
			(double a, double b, double value, double expected) =>
				Curves.InverseLerp(a, b, value).ShouldBe(expected),
			[
				(0.0, 10.0, 5.0, 0.5),
				(10.0, 20.0, 15.0, 0.5),
				(0.0, 10.0, 0.0, 0.0),
				(0.0, 10.0, 10.0, 1.0),
				(0.0, 10.0, 15.0, 1.5),
				(0.0, 10.0, -5.0, -0.5),
				(10.0, 0.0, 2.5, 0.75),
			]
		);

		Curves.InverseLerp(3.0, 3.0, 7.0).ShouldBe(0.0);
		Curves.InverseLerp(2.0, 6.0, double.Lerp(2.0, 6.0, 0.25)).ShouldBe(0.25);
	}

	[Fact]
	public void Remap_MovesTheValueAndDoesNotClamp() =>
		Cases.Each(
			(
				double value,
				double fromMin,
				double fromMax,
				double toMin,
				double toMax,
				double expected
			) => Curves.Remap(value, fromMin, fromMax, toMin, toMax).ShouldBe(expected),
			[
				(5.0, 0.0, 10.0, 0.0, 100.0, 50.0),
				(15.0, 0.0, 10.0, 0.0, 100.0, 150.0),
				(-5.0, 0.0, 10.0, 0.0, 100.0, -50.0),
				(0.25, 0.0, 1.0, 10.0, 20.0, 12.5),
				(2.0, 0.0, 4.0, 1.0, 0.0, 0.5),
				(3.0, 5.0, 5.0, 8.0, 9.0, 8.0),
			]
		);

	[Fact]
	public void RemapClamped_StopsAtTheEnds() =>
		Cases.Each(
			(
				double value,
				double fromMin,
				double fromMax,
				double toMin,
				double toMax,
				double expected
			) => Curves.RemapClamped(value, fromMin, fromMax, toMin, toMax).ShouldBe(expected),
			[
				(5.0, 0.0, 10.0, 0.0, 100.0, 50.0),
				(15.0, 0.0, 10.0, 0.0, 100.0, 100.0),
				(-5.0, 0.0, 10.0, 0.0, 100.0, 0.0),
				(10.0, 0.0, 10.0, 0.1, 0.7, 0.7),
				(20.0, 0.0, 10.0, 1.0, 0.0, 0.0),
			]
		);

	[Fact]
	public void SmoothStep()
	{
		Cases.Each(
			(double x, double expected) => Curves.SmoothStep(0.0, 1.0, x).ShouldBe(expected),
			[
				(0.0, 0.0),
				(0.25, 0.15625),
				(0.5, 0.5),
				(0.75, 0.84375),
				(1.0, 1.0),
				(-1.0, 0.0),
				(2.0, 1.0),
			]
		);

		Curves.SmoothStep(10.0, 20.0, 15.0).ShouldBe(0.5);
		Curves.SmoothStep(10.0, 20.0, 10.0).ShouldBe(0.0);
		Curves.SmoothStep(10.0, 20.0, 25.0).ShouldBe(1.0);
		Curves.SmoothStep(20.0, 10.0, 17.5).ShouldBe(0.15625);
		Curves.SmootherStep(10.0, 20.0, 15.0).ShouldBe(0.5);

		Curves.SmoothStep(5.0, 5.0, 4.9).ShouldBe(0.0);
		Curves.SmoothStep(5.0, 5.0, 5.0).ShouldBe(1.0);
		Curves.SmootherStep(5.0, 5.0, 6.0).ShouldBe(1.0);
	}

	[Fact]
	public void SmootherStep_FollowsPerlinsPolynomial() =>
		Cases.Each(
			(double x, double expected) => Curves.SmootherStep(0.0, 1.0, x).ShouldBe(expected),
			[
				(0.0, 0.0),
				(0.25, 0.103515625),
				(0.5, 0.5),
				(0.75, 0.896484375),
				(1.0, 1.0),
				(-1.0, 0.0),
				(2.0, 1.0),
			]
		);
}
