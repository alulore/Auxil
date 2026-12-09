namespace Auxil.Maths;

/// <summary>
/// Fading values over time: exponential decay by half-life (memories, moods, reputation), exponential
/// approach to a target, and a straight line down to zero. Results are the same on every machine because they
/// use <see cref="ExactMath.Exp2(double)" />. Times can be in any unit as long as <c>halfLife</c>,
/// <c>duration</c> and <c>elapsed</c> use the same one.
/// </summary>
[PublicAPI]
public static class Fade
{
	/// <summary>
	/// How much is left after <paramref name="elapsed" /> time: <c>2^(−elapsed / halfLife)</c>. 1 at the start,
	/// 0.5 after one half-life, 0.25 after two.
	/// </summary>
	/// <param name="halfLife">The time it takes to halve. Finite and greater than 0.</param>
	/// <param name="elapsed">The time passed. Finite and at least 0.</param>
	public static double Factor(double halfLife, double elapsed)
	{
		RequirePositive(halfLife, nameof(halfLife));
		RequireNotNegative(elapsed, nameof(elapsed));
		return ExactMath.Exp2(-(elapsed / halfLife));
	}

	/// <inheritdoc cref="Factor(double, double)" />
	public static float Factor(float halfLife, float elapsed) =>
		(float)Factor((double)halfLife, elapsed);

	/// <summary>
	/// <paramref name="value" /> after <paramref name="elapsed" /> time of halving every
	/// <paramref name="halfLife" />: <c>value × 2^(−elapsed / halfLife)</c>. <c>HalfLife(1, 30, 30)</c> is exactly 0.5.
	/// </summary>
	/// <param name="value">The starting value.</param>
	/// <param name="halfLife">The time it takes to halve. Finite and greater than 0.</param>
	/// <param name="elapsed">The time passed. Finite and at least 0.</param>
	public static double HalfLife(double value, double halfLife, double elapsed) =>
		value * Factor(halfLife, elapsed);

	/// <inheritdoc cref="HalfLife(double, double, double)" />
	public static float HalfLife(float value, float halfLife, float elapsed) =>
		(float)HalfLife((double)value, halfLife, elapsed);

	/// <summary>
	/// Moves <paramref name="current" /> toward <paramref name="target" /> by exponential approach: after one
	/// half-life the gap is halved, after two it is a quarter. Frame-rate independent: one step of 0.2 gives
	/// the same result as ten steps of 0.02. With no time passed the result is exactly
	/// <paramref name="current" />.
	/// </summary>
	/// <param name="current">The value now.</param>
	/// <param name="target">The value it approaches.</param>
	/// <param name="halfLife">The time it takes to close half the gap. Finite and greater than 0.</param>
	/// <param name="elapsed">The time passed. Finite and at least 0.</param>
	public static double Toward(double current, double target, double halfLife, double elapsed)
	{
		double remaining = Factor(halfLife, elapsed);
		return remaining == 0.0 ? target : current + ((target - current) * (1.0 - remaining));
	}

	/// <inheritdoc cref="Toward(double, double, double, double)" />
	public static float Toward(float current, float target, float halfLife, float elapsed) =>
		(float)Toward((double)current, target, halfLife, elapsed);

	/// <summary>
	/// <paramref name="value" /> falling in a straight line to 0 over <paramref name="duration" />, then staying 0.
	/// </summary>
	/// <param name="value">The starting value.</param>
	/// <param name="duration">The time it takes to reach 0. Finite and greater than 0.</param>
	/// <param name="elapsed">The time passed. Finite and at least 0.</param>
	public static double Linear(double value, double duration, double elapsed)
	{
		RequirePositive(duration, nameof(duration));
		RequireNotNegative(elapsed, nameof(elapsed));
		return elapsed >= duration ? 0.0 : value * (1.0 - (elapsed / duration));
	}

	/// <inheritdoc cref="Linear(double, double, double)" />
	public static float Linear(float value, float duration, float elapsed) =>
		(float)Linear((double)value, duration, elapsed);

	private static void RequirePositive(double value, string name)
	{
		if (!double.IsFinite(value) || value <= 0.0)
		{
			throw new ArgumentOutOfRangeException(
				name,
				value,
				$"{name} must be a finite number greater than 0."
			);
		}
	}

	private static void RequireNotNegative(double value, string name)
	{
		if (!double.IsFinite(value) || value < 0.0)
		{
			throw new ArgumentOutOfRangeException(
				name,
				value,
				$"{name} must be a finite number of at least 0."
			);
		}
	}
}
