namespace Auxil.Maths;

/// <summary>
/// Small helpers for mapping a number from one range to another and for smooth steps. They use only
/// <c>+ - * /</c> and comparisons, so results are the same on every machine. There is no <c>Lerp</c> or
/// <c>Clamp</c> here: use <c>double.Lerp(a, b, t)</c> and <c>Math.Clamp(value, min, max)</c>, which .NET already has.
/// </summary>
[PublicAPI]
public static class Curves
{
	/// <summary>
	/// Where <paramref name="value" /> lies between <paramref name="a" /> and <paramref name="b" />:
	/// 0 at <paramref name="a" />, 1 at <paramref name="b" />, outside 0 to 1 beyond them (not clamped).
	/// The inverse of <c>double.Lerp</c>. When <paramref name="a" /> equals <paramref name="b" /> the result is 0.
	/// </summary>
	/// <param name="a">The value that gives 0.</param>
	/// <param name="b">The value that gives 1.</param>
	/// <param name="value">The value to place.</param>
	public static double InverseLerp(double a, double b, double value) =>
		a == b ? 0.0 : (value - a) / (b - a);

	/// <inheritdoc cref="InverseLerp(double, double, double)" />
	public static float InverseLerp(float a, float b, float value) =>
		(float)InverseLerp((double)a, b, value);

	/// <summary>
	/// Moves <paramref name="value" /> from the range <paramref name="fromMin" /> to <paramref name="fromMax" />
	/// into the range <paramref name="toMin" /> to <paramref name="toMax" />, keeping its relative position.
	/// Not clamped: a value outside the first range lands outside the second. An empty first range gives
	/// <paramref name="toMin" />.
	/// </summary>
	/// <param name="value">The value to move.</param>
	/// <param name="fromMin">The start of the original range.</param>
	/// <param name="fromMax">The end of the original range.</param>
	/// <param name="toMin">The start of the new range.</param>
	/// <param name="toMax">The end of the new range.</param>
	public static double Remap(
		double value,
		double fromMin,
		double fromMax,
		double toMin,
		double toMax
	) => toMin + ((toMax - toMin) * InverseLerp(fromMin, fromMax, value));

	/// <inheritdoc cref="Remap(double, double, double, double, double)" />
	public static float Remap(
		float value,
		float fromMin,
		float fromMax,
		float toMin,
		float toMax
	) => (float)Remap((double)value, fromMin, fromMax, toMin, toMax);

	/// <summary>
	/// Like <see cref="Remap(double, double, double, double, double)" /> but a value outside the first range
	/// gives <paramref name="toMin" /> or <paramref name="toMax" /> exactly.
	/// </summary>
	/// <param name="value">The value to move.</param>
	/// <param name="fromMin">The start of the original range.</param>
	/// <param name="fromMax">The end of the original range.</param>
	/// <param name="toMin">The start of the new range.</param>
	/// <param name="toMax">The end of the new range.</param>
	public static double RemapClamped(
		double value,
		double fromMin,
		double fromMax,
		double toMin,
		double toMax
	)
	{
		double t = InverseLerp(fromMin, fromMax, value);

		if (t <= 0.0)
		{
			return toMin;
		}

		return t >= 1.0 ? toMax : toMin + ((toMax - toMin) * t);
	}

	/// <inheritdoc cref="RemapClamped(double, double, double, double, double)" />
	public static float RemapClamped(
		float value,
		float fromMin,
		float fromMax,
		float toMin,
		float toMax
	) => (float)RemapClamped((double)value, fromMin, fromMax, toMin, toMax);

	/// <summary>
	/// The classic smooth step: 0 at or below <paramref name="edge0" />, 1 at or above <paramref name="edge1" />,
	/// and <c>3t² − 2t³</c> between, with a flat start and end. Equal edges give a hard step at the edge.
	/// </summary>
	/// <param name="edge0">Where the step starts.</param>
	/// <param name="edge1">Where the step ends.</param>
	/// <param name="x">The input.</param>
	public static double SmoothStep(double edge0, double edge1, double x)
	{
		double t = StepProgress(edge0, edge1, x);
		return t * t * (3.0 - (2.0 * t));
	}

	/// <inheritdoc cref="SmoothStep(double, double, double)" />
	public static float SmoothStep(float edge0, float edge1, float x) =>
		(float)SmoothStep((double)edge0, edge1, x);

	/// <summary>
	/// Ken Perlin's smoother step: like <see cref="SmoothStep(double, double, double)" /> but
	/// <c>6t⁵ − 15t⁴ + 10t³</c>, which also has a flat start and end in the second derivative.
	/// </summary>
	/// <param name="edge0">Where the step starts.</param>
	/// <param name="edge1">Where the step ends.</param>
	/// <param name="x">The input.</param>
	public static double SmootherStep(double edge0, double edge1, double x)
	{
		double t = StepProgress(edge0, edge1, x);
		return t * t * t * ((t * ((6.0 * t) - 15.0)) + 10.0);
	}

	/// <inheritdoc cref="SmootherStep(double, double, double)" />
	public static float SmootherStep(float edge0, float edge1, float x) =>
		(float)SmootherStep((double)edge0, edge1, x);

	private static double StepProgress(double edge0, double edge1, double x)
	{
		if (edge0 == edge1)
		{
			return x < edge0 ? 0.0 : 1.0;
		}

		double t = (x - edge0) / (edge1 - edge0);

		if (t <= 0.0)
		{
			return 0.0;
		}

		return t >= 1.0 ? 1.0 : t;
	}
}
