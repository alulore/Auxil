using Auxil.Maths;

namespace Auxil.Tests.Maths;

/// <summary>Easing functions: exact end points, known values, shapes and the EaseKind lookup.</summary>
public sealed class EaseTests
{
	public static TheoryData<EaseKind> AllKinds => [.. Enum.GetValues<EaseKind>()];

	public static TheoryData<EaseKind> InOutKinds =>
		[
			EaseKind.InOutQuad,
			EaseKind.InOutCubic,
			EaseKind.InOutQuart,
			EaseKind.InOutQuint,
			EaseKind.InOutSine,
			EaseKind.InOutExpo,
			EaseKind.InOutCirc,
			EaseKind.InOutBack,
			EaseKind.InOutElastic,
			EaseKind.InOutBounce,
		];

	public static TheoryData<EaseKind> SmoothInOutKinds =>
		[
			EaseKind.InOutQuad,
			EaseKind.InOutCubic,
			EaseKind.InOutQuart,
			EaseKind.InOutQuint,
			EaseKind.InOutSine,
			EaseKind.InOutExpo,
			EaseKind.InOutCirc,
		];

	[Theory]
	[MemberData(nameof(AllKinds))]
	public void Apply_StartsAtZeroAndEndsAtOneExactly(EaseKind kind)
	{
		Ease.Apply(kind, 0.0).ShouldBe(0.0);
		Ease.Apply(kind, 1.0).ShouldBe(1.0);
		Ease.Apply(kind, 0f).ShouldBe(0f);
		Ease.Apply(kind, 1f).ShouldBe(1f);
	}

	[Theory]
	[MemberData(nameof(InOutKinds))]
	public void InOut_PassesThroughTheMiddle(EaseKind kind) =>
		Ease.Apply(kind, 0.5).ShouldBe(0.5, 1e-12);

	[Theory]
	[MemberData(nameof(SmoothInOutKinds))]
	public void InOut_IsPointSymmetric(EaseKind kind) =>
		WorstSymmetryError(t => Ease.Apply(kind, t)).ShouldBeLessThan(1e-12);

	[Fact]
	public void Apply_MatchesTheNamedMethods()
	{
		Ease.Apply(EaseKind.Linear, 0.3).ShouldBe(Ease.Linear(0.3));
		Ease.Apply(EaseKind.InQuad, 0.3).ShouldBe(Ease.InQuad(0.3));
		Ease.Apply(EaseKind.OutCubic, 0.3).ShouldBe(Ease.OutCubic(0.3));
		Ease.Apply(EaseKind.InOutQuart, 0.3).ShouldBe(Ease.InOutQuart(0.3));
		Ease.Apply(EaseKind.InQuint, 0.3).ShouldBe(Ease.InQuint(0.3));
		Ease.Apply(EaseKind.OutSine, 0.3).ShouldBe(Ease.OutSine(0.3));
		Ease.Apply(EaseKind.InOutExpo, 0.3).ShouldBe(Ease.InOutExpo(0.3));
		Ease.Apply(EaseKind.OutCirc, 0.3).ShouldBe(Ease.OutCirc(0.3));
		Ease.Apply(EaseKind.InBack, 0.3).ShouldBe(Ease.InBack(0.3));
		Ease.Apply(EaseKind.OutElastic, 0.3).ShouldBe(Ease.OutElastic(0.3));
		Ease.Apply(EaseKind.InOutBounce, 0.3).ShouldBe(Ease.InOutBounce(0.3));
	}

	[Fact]
	public void Apply_RejectsAnUnknownKind() =>
		Should.Throw<ArgumentOutOfRangeException>(() => Ease.Apply((EaseKind)999, 0.5));

	[Theory]
	[InlineData(EaseKind.InQuad, 0.5, 0.25)]
	[InlineData(EaseKind.OutQuad, 0.5, 0.75)]
	[InlineData(EaseKind.InOutQuad, 0.25, 0.125)]
	[InlineData(EaseKind.InOutQuad, 0.75, 0.875)]
	[InlineData(EaseKind.InCubic, 0.5, 0.125)]
	[InlineData(EaseKind.OutCubic, 0.5, 0.875)]
	[InlineData(EaseKind.InOutCubic, 0.25, 0.0625)]
	[InlineData(EaseKind.InQuart, 0.5, 0.0625)]
	[InlineData(EaseKind.InOutQuart, 0.25, 0.03125)]
	[InlineData(EaseKind.InQuint, 0.5, 0.03125)]
	[InlineData(EaseKind.InOutQuint, 0.25, 0.015625)]
	[InlineData(EaseKind.InExpo, 0.5, 0.03125)]
	[InlineData(EaseKind.OutExpo, 0.5, 0.96875)]
	[InlineData(EaseKind.InOutExpo, 0.25, 0.015625)]
	[InlineData(EaseKind.InBounce, 0.5, 0.234375)]
	[InlineData(EaseKind.OutBounce, 0.5, 0.765625)]
	[InlineData(EaseKind.OutBounce, 0.2, 0.30250000000000005)]
	[InlineData(EaseKind.Linear, 0.3, 0.3)]
	public void Apply_GivesKnownValues(EaseKind kind, double t, double expected) =>
		Ease.Apply(kind, t).ShouldBe(expected, 1e-12);

	[Theory]
	[InlineData(EaseKind.InSine, 0.5, 0.2928932188134524)]
	[InlineData(EaseKind.OutSine, 0.5, 0.7071067811865476)]
	[InlineData(EaseKind.InOutSine, 0.25, 0.14644660940672624)]
	[InlineData(EaseKind.InCirc, 0.5, 0.1339745962155614)]
	[InlineData(EaseKind.OutCirc, 0.5, 0.8660254037844386)]
	[InlineData(EaseKind.InBack, 0.5, -0.0876975)]
	[InlineData(EaseKind.OutBack, 0.5, 1.0876975)]
	public void Apply_GivesKnownValuesForSineCircAndBack(
		EaseKind kind,
		double t,
		double expected
	) => Ease.Apply(kind, t).ShouldBe(expected, 1e-12);

	[Theory]
	[InlineData(EaseKind.InQuad)]
	[InlineData(EaseKind.OutQuad)]
	[InlineData(EaseKind.InOutQuad)]
	[InlineData(EaseKind.InCubic)]
	[InlineData(EaseKind.OutCubic)]
	[InlineData(EaseKind.InOutCubic)]
	[InlineData(EaseKind.InQuart)]
	[InlineData(EaseKind.OutQuart)]
	[InlineData(EaseKind.InOutQuart)]
	[InlineData(EaseKind.InQuint)]
	[InlineData(EaseKind.OutQuint)]
	[InlineData(EaseKind.InOutQuint)]
	[InlineData(EaseKind.InSine)]
	[InlineData(EaseKind.OutSine)]
	[InlineData(EaseKind.InOutSine)]
	[InlineData(EaseKind.InExpo)]
	[InlineData(EaseKind.OutExpo)]
	[InlineData(EaseKind.InOutExpo)]
	[InlineData(EaseKind.InCirc)]
	[InlineData(EaseKind.OutCirc)]
	[InlineData(EaseKind.InOutCirc)]
	public void Apply_RisesWithoutGoingBackOrOvershooting(EaseKind kind) =>
		StaysInsideAndNeverFalls(t => Ease.Apply(kind, t)).ShouldBeTrue();

	[Fact]
	public void Back_DipsBelowZeroOrAboveOneOnPurpose()
	{
		Ease.InBack(0.2).ShouldBeLessThan(0.0);
		Ease.OutBack(0.8).ShouldBeGreaterThan(1.0);
		Ease.InOutBack(0.1).ShouldBeLessThan(0.0);
		Ease.InOutBack(0.9).ShouldBeGreaterThan(1.0);
	}

	[Fact]
	public void Elastic_RingsAroundTheEnd()
	{
		Ease.OutElastic(0.1).ShouldBeGreaterThan(1.0);
		Ease.OutElastic(0.25).ShouldBeLessThan(1.0);
		Ease.InElastic(0.9).ShouldBeLessThan(0.0);
	}

	[Fact]
	public void Bounce_TouchesOneOnEachBounceAndFallsBackBetween()
	{
		Ease.OutBounce(1.0 / 2.75).ShouldBe(1.0, 1e-12);
		Ease.OutBounce(1.5 / 2.75).ShouldBe(0.75, 1e-12);
		Ease.OutBounce(2.0 / 2.75).ShouldBe(1.0, 1e-12);
		Ease.OutBounce(2.25 / 2.75).ShouldBe(0.9375, 1e-12);
		Ease.OutBounce(2.5 / 2.75).ShouldBe(1.0, 1e-12);
	}

	[Fact]
	public void Ease_IsNotClampedOutsideZeroToOne()
	{
		Ease.Linear(1.5).ShouldBe(1.5);
		Ease.InQuad(2.0).ShouldBe(4.0);
		Ease.InQuad(-2.0).ShouldBe(4.0);
		Ease.OutQuad(2.0).ShouldBe(0.0);
		Ease.OutCirc(2.0).ShouldBe(0.0);
		double.IsNaN(Ease.InCirc(2.0)).ShouldBeTrue();
	}

	[Fact]
	public void FloatOverloads_AgreeWithDouble()
	{
		Ease.InOutCubic(0.3f).ShouldBe((float)Ease.InOutCubic(0.3f));
		Ease.OutElastic(0.3f).ShouldBe((float)Ease.OutElastic(0.3f));
		Ease.Linear(0.25f).ShouldBe(0.25f);
		Ease.Apply(EaseKind.OutQuad, 0.5f).ShouldBe(0.75f);
	}

	private static double WorstSymmetryError(Func<double, double> ease)
	{
		double worst = 0.0;

		for (int i = 0; i <= 100; i++)
		{
			double t = i / 100.0;
			worst = Math.Max(worst, Math.Abs(ease(t) + ease(1.0 - t) - 1.0));
		}

		return worst;
	}

	private static bool StaysInsideAndNeverFalls(Func<double, double> ease)
	{
		double previous = 0.0;

		for (int i = 1; i <= 1000; i++)
		{
			double value = ease(i / 1000.0);

			if (value < previous || value > 1.0)
			{
				return false;
			}

			previous = value;
		}

		return true;
	}
}
