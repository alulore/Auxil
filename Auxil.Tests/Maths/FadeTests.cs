using Auxil.Maths;

namespace Auxil.Tests.Maths;

/// <summary>Half-life decay, exponential approach and linear fade.</summary>
public sealed class FadeTests
{
	[Fact]
	public void HalfLife_HalvesEveryHalfLifeExactly()
	{
		Fade.HalfLife(1.0, 30.0, 30.0).ShouldBe(0.5);
		Fade.HalfLife(1.0, 30.0, 60.0).ShouldBe(0.25);
		Fade.HalfLife(8.0, 10.0, 30.0).ShouldBe(1.0);
		Fade.HalfLife(5.0, 30.0, 0.0).ShouldBe(5.0);
	}

	[Fact]
	public void HalfLife_FadesSmoothlyBetweenHalfLives()
	{
		Fade.HalfLife(1.0, 30.0, 15.0).ShouldBe(0.7071067811865476, 1e-15);
		Fade.HalfLife(100.0, 7.0, 1000.0).ShouldBe(0.0, 1e-30);
	}

	[Fact]
	public void Factor_IsTheMultiplierBehindHalfLife()
	{
		Fade.Factor(10.0, 0.0).ShouldBe(1.0);
		Fade.Factor(10.0, 10.0).ShouldBe(0.5);
		Fade.Factor(10.0, 1e9).ShouldBe(0.0);
	}

	[Fact]
	public void Toward_ClosesHalfTheGapPerHalfLife()
	{
		Fade.Toward(0.0, 10.0, 5.0, 5.0).ShouldBe(5.0);
		Fade.Toward(0.0, 10.0, 5.0, 10.0).ShouldBe(7.5);
		Fade.Toward(10.0, 0.0, 5.0, 5.0).ShouldBe(5.0);
	}

	[Fact]
	public void Toward_ReturnsTheStartWhenNoTimePassedAndTheTargetWhenLongAgo()
	{
		Fade.Toward(0.1, 0.3, 5.0, 0.0).ShouldBe(0.1);
		Fade.Toward(0.1, 0.3, 5.0, 1e9).ShouldBe(0.3);
	}

	[Fact]
	public void Toward_IsFrameRateIndependent()
	{
		double oneStep = Fade.Toward(0.0, 10.0, 1.5, 0.2);
		double tenSteps = Repeat(0.0, 10.0, 1.5, 0.02, 10);

		tenSteps.ShouldBe(oneStep, 1e-12);
	}

	[Theory]
	[InlineData(10.0, 5.0, 0.0, 10.0)]
	[InlineData(10.0, 5.0, 2.5, 5.0)]
	[InlineData(10.0, 5.0, 5.0, 0.0)]
	[InlineData(10.0, 5.0, 50.0, 0.0)]
	public void Linear_FallsToZeroAndStaysThere(
		double value,
		double duration,
		double elapsed,
		double expected
	) => Fade.Linear(value, duration, elapsed).ShouldBe(expected);

	[Fact]
	public void FloatOverloads_AgreeWithDouble()
	{
		Fade.HalfLife(1f, 30f, 30f).ShouldBe(0.5f);
		Fade.Factor(10f, 10f).ShouldBe(0.5f);
		Fade.Toward(0f, 10f, 5f, 5f).ShouldBe(5f);
		Fade.Linear(10f, 5f, 2.5f).ShouldBe(5f);
	}

	[Theory]
	[InlineData(0.0)]
	[InlineData(-1.0)]
	[InlineData(double.NaN)]
	[InlineData(double.PositiveInfinity)]
	public void HalfLife_RejectsABadHalfLife(double halfLife) =>
		Should
			.Throw<ArgumentOutOfRangeException>(() => Fade.HalfLife(1.0, halfLife, 1.0))
			.ParamName.ShouldBe("halfLife");

	[Theory]
	[InlineData(-0.5)]
	[InlineData(double.NaN)]
	[InlineData(double.PositiveInfinity)]
	public void HalfLife_RejectsABadElapsedTime(double elapsed) =>
		Should
			.Throw<ArgumentOutOfRangeException>(() => Fade.HalfLife(1.0, 10.0, elapsed))
			.ParamName.ShouldBe("elapsed");

	[Theory]
	[InlineData(0.0)]
	[InlineData(-3.0)]
	[InlineData(double.NaN)]
	public void Linear_RejectsABadDuration(double duration) =>
		Should
			.Throw<ArgumentOutOfRangeException>(() => Fade.Linear(1.0, duration, 1.0))
			.ParamName.ShouldBe("duration");

	[Fact]
	public void Toward_RejectsABadHalfLifeOrElapsedTime()
	{
		Should.Throw<ArgumentOutOfRangeException>(() => Fade.Toward(0.0, 1.0, 0.0, 1.0));
		Should.Throw<ArgumentOutOfRangeException>(() => Fade.Toward(0.0, 1.0, 1.0, -1.0));
	}

	private static double Repeat(
		double current,
		double target,
		double halfLife,
		double step,
		int count
	)
	{
		double value = current;

		for (int i = 0; i < count; i++)
		{
			value = Fade.Toward(value, target, halfLife, step);
		}

		return value;
	}
}
