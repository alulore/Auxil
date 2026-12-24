using System.Numerics;
using Auxil.Maths;

namespace Auxil.Tests.Maths;

/// <summary>Critically damped spring and exponential smoothing.</summary>
public sealed class SmoothTests
{
	[Fact]
	public void Damp()
	{
		(double value, double velocity) = RunDamp(0.0, 10.0, 0.5, 1.0 / 60.0, 600);

		value.ShouldBe(10.0, 1e-6);
		velocity.ShouldBe(0.0, 1e-5);

		WorstOvershoot(0.0, 10.0, 0.5, 1.0 / 60.0, 600, 0.0).ShouldBeLessThanOrEqualTo(0.0);
		WorstOvershoot(0.0, 10.0, 0.5, 1.0 / 60.0, 600, 500.0).ShouldBeLessThanOrEqualTo(0.0);
		WorstOvershoot(10.0, -5.0, 0.3, 0.05, 300, -80.0).ShouldBeLessThanOrEqualTo(0.0);

		(double coarse, double coarseVelocity) = RunDamp(0.0, 10.0, 0.8, 0.2, 1);
		(double fine, double fineVelocity) = RunDamp(0.0, 10.0, 0.8, 0.02, 10);

		fine.ShouldBe(coarse, 1e-9);
		fineVelocity.ShouldBe(coarseVelocity, 1e-9);

		double velocity2 = 0.0;

		double first = Smooth.Damp(0.0, 10.0, ref velocity2, 1.0, 0.1);
		double second = Smooth.Damp(first, 10.0, ref velocity2, 1.0, 0.1);

		first.ShouldBeGreaterThan(0.0);
		(second - first).ShouldBeGreaterThan(first);

		(double value2, _) = RunDamp(0.0, 10.0, 1.0, 0.01, 400);

		value2.ShouldBeInRange(9.9, 10.0);

		double velocity3 = 0.0;

		double result = Smooth.Damp(0.0, 1000.0, ref velocity3, 0.5, 0.1, 5.0);

		result.ShouldBeLessThan(0.55);
		velocity3.ShouldBeLessThanOrEqualTo(5.0);
	}

	[Fact]
	public void Damp_WithNoTimePassedChangesNothing()
	{
		double velocity = 3.0;

		Smooth.Damp(2.0, 10.0, ref velocity, 0.5, 0.0).ShouldBe(2.0);
		velocity.ShouldBe(3.0);

		double velocity2 = 0.0;

		Smooth.Damp(4.0, 4.0, ref velocity2, 0.5, 0.1).ShouldBe(4.0);
		velocity2.ShouldBe(0.0);

		Vector2 value = new(0, 0);
		Vector2 velocity3 = Vector2.Zero;
		Vector2 target = new(10, -4);

		(value, float worstPast) = StepVector2(value, target, ref velocity3, 600);

		value.X.ShouldBe(10f, 1e-3f);
		value.Y.ShouldBe(-4f, 1e-3f);
		worstPast.ShouldBeLessThanOrEqualTo(1e-4f);
	}

	[Fact]
	public void Damp_Vector2_LimitsTheLengthOfTheMovement()
	{
		Vector2 velocity = Vector2.Zero;

		Vector2 result = Smooth.Damp(
			Vector2.Zero,
			new Vector2(300, 400),
			ref velocity,
			0.5f,
			0.1f,
			10f
		);

		result.Length().ShouldBeLessThan(1.1f);
		(result.Y / result.X).ShouldBe(4f / 3f, 1e-3f);

		Vector3 value = new(1, 2, 3);
		Vector3 velocity2 = Vector3.Zero;
		Vector3 target = new(-3, 8, 0);

		value = StepVector3(value, target, ref velocity2, 600);

		(value - target).Length().ShouldBeLessThan(1e-3f);

		Vector3 velocity3 = new(1000, 0, 0);

		Vector3 result2 = Smooth.Damp(
			new Vector3(0, 0, 0),
			new Vector3(1, 0, 0),
			ref velocity3,
			0.1f,
			0.5f
		);

		result2.ShouldBe(new Vector3(1, 0, 0));
		velocity3.ShouldBe(Vector3.Zero);
	}

	[Fact]
	public void Toward()
	{
		Smooth.Toward(0.0, 10.0, 2.0, 2.0).ShouldBe(5.0);
		Smooth.Toward(0.0, 10.0, 2.0, 4.0).ShouldBe(7.5);

		double coarse = Smooth.Toward(0.0, 10.0, 1.3, 0.2);
		double fine = RepeatToward(0.0, 10.0, 1.3, 0.02, 10);

		fine.ShouldBe(coarse, 1e-12);

		Smooth.Toward(2.0, 9.0, 3.0, 0.7).ShouldBe(Fade.Toward(2.0, 9.0, 3.0, 0.7));

		Smooth.Toward(new Vector2(0, 10), new Vector2(10, 0), 1f, 1f).ShouldBe(new Vector2(5, 5));
		Smooth
			.Toward(new Vector3(0, 10, 4), new Vector3(10, 0, 4), 1f, 1f)
			.ShouldBe(new Vector3(5, 5, 4));
	}

	[Fact]
	public void Damp_RejectsBadArguments()
	{
		double velocity = 0.0;

		Should
			.Throw<ArgumentOutOfRangeException>(() => Smooth.Damp(0.0, 1.0, ref velocity, 0.0, 0.1))
			.ParamName.ShouldBe("smoothTime");
		Should
			.Throw<ArgumentOutOfRangeException>(() =>
				Smooth.Damp(0.0, 1.0, ref velocity, 1.0, -0.1)
			)
			.ParamName.ShouldBe("deltaTime");
		Should
			.Throw<ArgumentOutOfRangeException>(() =>
				Smooth.Damp(0.0, 1.0, ref velocity, 1.0, double.NaN)
			)
			.ParamName.ShouldBe("deltaTime");
		Should
			.Throw<ArgumentOutOfRangeException>(() =>
				Smooth.Damp(0.0, 1.0, ref velocity, 1.0, 0.1, 0.0)
			)
			.ParamName.ShouldBe("maxSpeed");
	}

	private static (double Value, double Velocity) RunDamp(
		double start,
		double target,
		double smoothTime,
		double step,
		int count
	)
	{
		double value = start;
		double velocity = 0.0;

		for (int i = 0; i < count; i++)
		{
			value = Smooth.Damp(value, target, ref velocity, smoothTime, step);
		}

		return (value, velocity);
	}

	private static double WorstOvershoot(
		double start,
		double target,
		double smoothTime,
		double step,
		int count,
		double velocity
	)
	{
		double value = start;
		double speed = velocity;
		double direction = Math.Sign(target - start);
		double worst = double.NegativeInfinity;

		for (int i = 0; i < count; i++)
		{
			value = Smooth.Damp(value, target, ref speed, smoothTime, step);
			worst = Math.Max(worst, (value - target) * direction);
		}

		return worst;
	}

	private static (Vector2 Value, float WorstPast) StepVector2(
		Vector2 value,
		Vector2 target,
		ref Vector2 velocity,
		int count
	)
	{
		Vector2 current = value;
		float worst = float.NegativeInfinity;
		Vector2 direction = Vector2.Normalize(target - value);

		for (int i = 0; i < count; i++)
		{
			current = Smooth.Damp(current, target, ref velocity, 0.5f, 1f / 60f);
			worst = Math.Max(worst, Vector2.Dot(current - target, direction));
		}

		return (current, worst);
	}

	private static Vector3 StepVector3(
		Vector3 value,
		Vector3 target,
		ref Vector3 velocity,
		int count
	)
	{
		Vector3 current = value;

		for (int i = 0; i < count; i++)
		{
			current = Smooth.Damp(current, target, ref velocity, 0.5f, 1f / 60f);
		}

		return current;
	}

	private static double RepeatToward(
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
			value = Smooth.Toward(value, target, halfLife, step);
		}

		return value;
	}
}
