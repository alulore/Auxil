using System.Numerics;

namespace Auxil.Maths;

/// <summary>
/// Smoothing a value toward a moving target, frame by frame, for cameras, UI, meters and followers. Not part of
/// saved state, but it still uses <see cref="ExactMath" /> so it is deterministic anyway.
/// </summary>
/// <remarks>
/// <see cref="Damp(double, double, ref double, double, double, double)" /> is a critically damped spring, the
/// well-known formulation from Game Programming Gems 4 (chapter 1.10), written from its closed-form solution:
/// with <c>ω = 2 / smoothTime</c>, a spring pulled toward the target moves as
/// <c>x(t) = target + (change + (velocity + ω·change)·t)·e^(−ω·t)</c>. Using the exact solution (instead of a
/// polynomial approximation of the exponential) means many small steps and one big step agree. A step never
/// passes a fixed target.
/// </remarks>
[PublicAPI]
public static class Smooth
{
	/// <summary>
	/// Moves <paramref name="current" /> toward <paramref name="target" /> with a critically damped spring: it
	/// speeds up, then eases in without overshooting a fixed target. Call it every frame and keep the
	/// <paramref name="velocity" /> between calls (start it at 0).
	/// </summary>
	/// <param name="current">The value now.</param>
	/// <param name="target">The value to reach.</param>
	/// <param name="velocity">The speed carried between calls. Updated by this call.</param>
	/// <param name="smoothTime">About how long it takes to reach the target. Finite and greater than 0.</param>
	/// <param name="deltaTime">The time since the last call. Finite and at least 0.</param>
	/// <param name="maxSpeed">The fastest it may move. Greater than 0, unlimited by default.</param>
	public static double Damp(
		double current,
		double target,
		ref double velocity,
		double smoothTime,
		double deltaTime,
		double maxSpeed = double.PositiveInfinity
	)
	{
		Validate(smoothTime, deltaTime, maxSpeed);
		double omega = 2.0 / smoothTime;
		double decay = ExactMath.Exp(-(omega * deltaTime));
		double maxChange = maxSpeed * smoothTime;
		double change = Math.Clamp(current - target, -maxChange, maxChange);
		double reachable = current - change;
		double output = reachable + Offset(change, ref velocity, omega, decay, deltaTime);

		if ((target - current > 0.0) == (output > target))
		{
			velocity = 0.0;
			return target;
		}

		return output;
	}

	/// <inheritdoc cref="Damp(double, double, ref double, double, double, double)" />
	public static float Damp(
		float current,
		float target,
		ref float velocity,
		float smoothTime,
		float deltaTime,
		float maxSpeed = float.PositiveInfinity
	)
	{
		double speed = velocity;
		float result = (float)Damp(current, target, ref speed, smoothTime, deltaTime, maxSpeed);
		velocity = (float)speed;
		return result;
	}

	/// <summary>
	/// Moves a point toward <paramref name="target" /> with a critically damped spring, like
	/// <see cref="Damp(double, double, ref double, double, double, double)" />. <paramref name="maxSpeed" /> limits
	/// the length of the movement, not each axis.
	/// </summary>
	/// <param name="current">The point now.</param>
	/// <param name="target">The point to reach.</param>
	/// <param name="velocity">The speed carried between calls. Updated by this call.</param>
	/// <param name="smoothTime">About how long it takes to reach the target. Finite and greater than 0.</param>
	/// <param name="deltaTime">The time since the last call. Finite and at least 0.</param>
	/// <param name="maxSpeed">The fastest it may move. Greater than 0, unlimited by default.</param>
	public static Vector2 Damp(
		Vector2 current,
		Vector2 target,
		ref Vector2 velocity,
		float smoothTime,
		float deltaTime,
		float maxSpeed = float.PositiveInfinity
	)
	{
		Validate(smoothTime, deltaTime, maxSpeed);
		double omega = 2.0 / smoothTime;
		double decay = ExactMath.Exp(-(omega * deltaTime));
		double maxChange = (double)maxSpeed * smoothTime;
		double changeX = (double)current.X - target.X;
		double changeY = (double)current.Y - target.Y;
		double scale = LimitScale((changeX * changeX) + (changeY * changeY), maxChange);
		changeX *= scale;
		changeY *= scale;
		double velocityX = velocity.X;
		double velocityY = velocity.Y;
		double outputX =
			current.X - changeX + Offset(changeX, ref velocityX, omega, decay, deltaTime);
		double outputY =
			current.Y - changeY + Offset(changeY, ref velocityY, omega, decay, deltaTime);
		double towardX = (double)target.X - current.X;
		double towardY = (double)target.Y - current.Y;
		double pastX = outputX - target.X;
		double pastY = outputY - target.Y;

		if ((towardX * pastX) + (towardY * pastY) > 0.0)
		{
			velocity = Vector2.Zero;
			return target;
		}

		velocity = new Vector2((float)velocityX, (float)velocityY);
		return new Vector2((float)outputX, (float)outputY);
	}

	/// <summary>
	/// Moves a point toward <paramref name="target" /> with a critically damped spring, like
	/// <see cref="Damp(double, double, ref double, double, double, double)" />. <paramref name="maxSpeed" /> limits
	/// the length of the movement, not each axis.
	/// </summary>
	/// <param name="current">The point now.</param>
	/// <param name="target">The point to reach.</param>
	/// <param name="velocity">The speed carried between calls. Updated by this call.</param>
	/// <param name="smoothTime">About how long it takes to reach the target. Finite and greater than 0.</param>
	/// <param name="deltaTime">The time since the last call. Finite and at least 0.</param>
	/// <param name="maxSpeed">The fastest it may move. Greater than 0, unlimited by default.</param>
	public static Vector3 Damp(
		Vector3 current,
		Vector3 target,
		ref Vector3 velocity,
		float smoothTime,
		float deltaTime,
		float maxSpeed = float.PositiveInfinity
	)
	{
		Validate(smoothTime, deltaTime, maxSpeed);
		double omega = 2.0 / smoothTime;
		double decay = ExactMath.Exp(-(omega * deltaTime));
		double maxChange = (double)maxSpeed * smoothTime;
		double changeX = (double)current.X - target.X;
		double changeY = (double)current.Y - target.Y;
		double changeZ = (double)current.Z - target.Z;
		double scale = LimitScale(
			(changeX * changeX) + (changeY * changeY) + (changeZ * changeZ),
			maxChange
		);
		changeX *= scale;
		changeY *= scale;
		changeZ *= scale;
		double velocityX = velocity.X;
		double velocityY = velocity.Y;
		double velocityZ = velocity.Z;
		double outputX =
			current.X - changeX + Offset(changeX, ref velocityX, omega, decay, deltaTime);
		double outputY =
			current.Y - changeY + Offset(changeY, ref velocityY, omega, decay, deltaTime);
		double outputZ =
			current.Z - changeZ + Offset(changeZ, ref velocityZ, omega, decay, deltaTime);
		double towardX = (double)target.X - current.X;
		double towardY = (double)target.Y - current.Y;
		double towardZ = (double)target.Z - current.Z;
		double pastX = outputX - target.X;
		double pastY = outputY - target.Y;
		double pastZ = outputZ - target.Z;

		if ((towardX * pastX) + (towardY * pastY) + (towardZ * pastZ) > 0.0)
		{
			velocity = Vector3.Zero;
			return target;
		}

		velocity = new Vector3((float)velocityX, (float)velocityY, (float)velocityZ);
		return new Vector3((float)outputX, (float)outputY, (float)outputZ);
	}

	/// <summary>
	/// Moves <paramref name="current" /> toward <paramref name="target" /> by exponential approach, independent of the
	/// frame rate: after one half-life the gap is halved. The same maths as
	/// <see cref="Fade.Toward(double, double, double, double)" />. Use it as
	/// <c>value = Smooth.Toward(value, target, 0.25, dt)</c> every frame.
	/// </summary>
	/// <param name="current">The value now.</param>
	/// <param name="target">The value it approaches.</param>
	/// <param name="halfLife">The time it takes to close half the gap. Finite and greater than 0.</param>
	/// <param name="deltaTime">The time since the last call. Finite and at least 0.</param>
	public static double Toward(double current, double target, double halfLife, double deltaTime) =>
		Fade.Toward(current, target, halfLife, deltaTime);

	/// <inheritdoc cref="Toward(double, double, double, double)" />
	public static float Toward(float current, float target, float halfLife, float deltaTime) =>
		Fade.Toward(current, target, halfLife, deltaTime);

	/// <summary>Moves a point toward <paramref name="target" /> by exponential approach, see <see cref="Toward(double, double, double, double)" />.</summary>
	/// <param name="current">The point now.</param>
	/// <param name="target">The point it approaches.</param>
	/// <param name="halfLife">The time it takes to close half the gap. Finite and greater than 0.</param>
	/// <param name="deltaTime">The time since the last call. Finite and at least 0.</param>
	public static Vector2 Toward(
		Vector2 current,
		Vector2 target,
		float halfLife,
		float deltaTime
	) =>
		new(
			Fade.Toward(current.X, target.X, halfLife, deltaTime),
			Fade.Toward(current.Y, target.Y, halfLife, deltaTime)
		);

	/// <summary>Moves a point toward <paramref name="target" /> by exponential approach, see <see cref="Toward(double, double, double, double)" />.</summary>
	/// <param name="current">The point now.</param>
	/// <param name="target">The point it approaches.</param>
	/// <param name="halfLife">The time it takes to close half the gap. Finite and greater than 0.</param>
	/// <param name="deltaTime">The time since the last call. Finite and at least 0.</param>
	public static Vector3 Toward(
		Vector3 current,
		Vector3 target,
		float halfLife,
		float deltaTime
	) =>
		new(
			Fade.Toward(current.X, target.X, halfLife, deltaTime),
			Fade.Toward(current.Y, target.Y, halfLife, deltaTime),
			Fade.Toward(current.Z, target.Z, halfLife, deltaTime)
		);

	private static double Offset(
		double change,
		ref double velocity,
		double omega,
		double decay,
		double deltaTime
	)
	{
		double carried = (velocity + (omega * change)) * deltaTime;
		velocity = (velocity - (omega * carried)) * decay;
		return (change + carried) * decay;
	}

	private static double LimitScale(double squaredLength, double maxChange) =>
		squaredLength > maxChange * maxChange ? maxChange / Math.Sqrt(squaredLength) : 1.0;

	private static void Validate(double smoothTime, double deltaTime, double maxSpeed)
	{
		if (!double.IsFinite(smoothTime) || smoothTime <= 0.0)
		{
			throw new ArgumentOutOfRangeException(
				nameof(smoothTime),
				smoothTime,
				"smoothTime must be a finite number greater than 0."
			);
		}

		if (!double.IsFinite(deltaTime) || deltaTime < 0.0)
		{
			throw new ArgumentOutOfRangeException(
				nameof(deltaTime),
				deltaTime,
				"deltaTime must be a finite number of at least 0."
			);
		}

		if (double.IsNaN(maxSpeed) || maxSpeed <= 0.0)
		{
			throw new ArgumentOutOfRangeException(
				nameof(maxSpeed),
				maxSpeed,
				"maxSpeed must be greater than 0."
			);
		}
	}
}
