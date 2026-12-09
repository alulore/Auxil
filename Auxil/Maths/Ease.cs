namespace Auxil.Maths;

/// <summary>
/// Easing functions that reshape a progress value <c>t</c> from 0 to 1, for animation, interpolation and fades.
/// Every function maps 0 to 0 and 1 to 1 exactly. Input outside 0 to 1 is not clamped, so the result keeps
/// going along the same formula; <c>Back</c> and <c>Elastic</c> overshoot by design, and <c>Circ</c> gives NaN
/// outside 0 to 1. The shapes are the standard Penner style easings, written from their formulas. Sine,
/// exponential and elastic use <see cref="ExactMath" />, so results are the same on every machine. Name an ease
/// in data with <see cref="EaseKind" /> and <see cref="Apply(EaseKind, double)" />. To blend between two values with an
/// eased <c>t</c>, use <c>double.Lerp(a, b, Ease.OutCubic(t))</c>.
/// </summary>
[PublicAPI]
public static class Ease
{
	private const double HALF_PI = 1.5707963267948966;
	private const double BACK = 1.70158;
	private const double BACK_IN_OUT = 2.5949095;
	private const double ELASTIC = 2.0943951023931953;
	private const double ELASTIC_IN_OUT = 1.3962634015954636;

	/// <summary>Applies the ease named by <paramref name="kind" />.</summary>
	/// <param name="kind">Which ease to use.</param>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double Apply(EaseKind kind, double t) =>
		kind switch
		{
			EaseKind.Linear => Linear(t),
			EaseKind.InQuad => InQuad(t),
			EaseKind.OutQuad => OutQuad(t),
			EaseKind.InOutQuad => InOutQuad(t),
			EaseKind.InCubic => InCubic(t),
			EaseKind.OutCubic => OutCubic(t),
			EaseKind.InOutCubic => InOutCubic(t),
			EaseKind.InQuart => InQuart(t),
			EaseKind.OutQuart => OutQuart(t),
			EaseKind.InOutQuart => InOutQuart(t),
			EaseKind.InQuint => InQuint(t),
			EaseKind.OutQuint => OutQuint(t),
			EaseKind.InOutQuint => InOutQuint(t),
			EaseKind.InSine => InSine(t),
			EaseKind.OutSine => OutSine(t),
			EaseKind.InOutSine => InOutSine(t),
			EaseKind.InExpo => InExpo(t),
			EaseKind.OutExpo => OutExpo(t),
			EaseKind.InOutExpo => InOutExpo(t),
			EaseKind.InCirc => InCirc(t),
			EaseKind.OutCirc => OutCirc(t),
			EaseKind.InOutCirc => InOutCirc(t),
			EaseKind.InBack => InBack(t),
			EaseKind.OutBack => OutBack(t),
			EaseKind.InOutBack => InOutBack(t),
			EaseKind.InElastic => InElastic(t),
			EaseKind.OutElastic => OutElastic(t),
			EaseKind.InOutElastic => InOutElastic(t),
			EaseKind.InBounce => InBounce(t),
			EaseKind.OutBounce => OutBounce(t),
			EaseKind.InOutBounce => InOutBounce(t),
			_ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown ease."),
		};

	/// <summary>No easing: the result is <paramref name="t" /> itself. f(0) = 0 and f(1) = 1.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double Linear(double t) => t;

	/// <summary>Starts slowly and speeds up, quadratic (t squared). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InQuad(double t) => Square(t);

	/// <summary>Starts fast and slows down, quadratic (t squared). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double OutQuad(double t) => 1.0 - Square(1.0 - t);

	/// <summary>Slow at both ends and fast in the middle, quadratic (t squared). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InOutQuad(double t) =>
		t < 0.5 ? 2.0 * Square(t) : 1.0 - (Square(2.0 - (2.0 * t)) / 2.0);

	/// <summary>Starts slowly and speeds up, cubic (t cubed). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InCubic(double t) => Cube(t);

	/// <summary>Starts fast and slows down, cubic (t cubed). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double OutCubic(double t) => 1.0 - Cube(1.0 - t);

	/// <summary>Slow at both ends and fast in the middle, cubic (t cubed). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InOutCubic(double t) =>
		t < 0.5 ? 4.0 * Cube(t) : 1.0 - (Cube(2.0 - (2.0 * t)) / 2.0);

	/// <summary>Starts slowly and speeds up, quartic (t to the fourth). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InQuart(double t) => Quart(t);

	/// <summary>Starts fast and slows down, quartic (t to the fourth). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double OutQuart(double t) => 1.0 - Quart(1.0 - t);

	/// <summary>Slow at both ends and fast in the middle, quartic (t to the fourth). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InOutQuart(double t) =>
		t < 0.5 ? 8.0 * Quart(t) : 1.0 - (Quart(2.0 - (2.0 * t)) / 2.0);

	/// <summary>Starts slowly and speeds up, quintic (t to the fifth). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InQuint(double t) => Quint(t);

	/// <summary>Starts fast and slows down, quintic (t to the fifth). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double OutQuint(double t) => 1.0 - Quint(1.0 - t);

	/// <summary>Slow at both ends and fast in the middle, quintic (t to the fifth). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InOutQuint(double t) =>
		t < 0.5 ? 16.0 * Quint(t) : 1.0 - (Quint(2.0 - (2.0 * t)) / 2.0);

	/// <summary>Starts slowly and speeds up, sine wave. f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InSine(double t) => 1.0 - OutSine(1.0 - t);

	/// <summary>Starts fast and slows down, sine wave. f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double OutSine(double t) => ExactMath.Sin(t * HALF_PI);

	/// <summary>Slow at both ends and fast in the middle, sine wave. f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InOutSine(double t) => 0.5 * (1.0 - ExactMath.Cos(Math.PI * t));

	/// <summary>Starts slowly and speeds up, exponential. f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InExpo(double t) => t == 0.0 ? 0.0 : ExactMath.Exp2((10.0 * t) - 10.0);

	/// <summary>Starts fast and slows down, exponential. f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double OutExpo(double t) => t == 1.0 ? 1.0 : 1.0 - ExactMath.Exp2(-10.0 * t);

	/// <summary>Slow at both ends and fast in the middle, exponential. f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InOutExpo(double t) =>
		t is 0.0 or 1.0 ? t
		: t < 0.5 ? ExactMath.Exp2((20.0 * t) - 10.0) / 2.0
		: (2.0 - ExactMath.Exp2((-20.0 * t) + 10.0)) / 2.0;

	/// <summary>Starts slowly and speeds up, circular arc. f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InCirc(double t) => 1.0 - Math.Sqrt(1.0 - Square(t));

	/// <summary>Starts fast and slows down, circular arc. f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double OutCirc(double t) => Math.Sqrt(1.0 - Square(t - 1.0));

	/// <summary>Slow at both ends and fast in the middle, circular arc. f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InOutCirc(double t) =>
		t < 0.5
			? (1.0 - Math.Sqrt(1.0 - Square(2.0 * t))) / 2.0
			: (Math.Sqrt(1.0 - Square(2.0 - (2.0 * t))) + 1.0) / 2.0;

	/// <summary>Starts slowly and speeds up, back (pulls back first, overshoots by about 10%). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InBack(double t) => Square(t) * (t + (BACK * (t - 1.0)));

	/// <summary>Starts fast and slows down, back (pulls back first, overshoots by about 10%). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double OutBack(double t) => 1.0 - InBack(1.0 - t);

	/// <summary>Slow at both ends and fast in the middle, back (pulls back first, overshoots by about 10%). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InOutBack(double t) =>
		t < 0.5
			? Square(2.0 * t) * ((2.0 * t) + (BACK_IN_OUT * ((2.0 * t) - 1.0))) / 2.0
			: (
				(Square((2.0 * t) - 2.0) * (((2.0 * t) - 2.0) + (BACK_IN_OUT * ((2.0 * t) - 1.0))))
				+ 2.0
			) / 2.0;

	/// <summary>Starts slowly and speeds up, elastic (a damped spring that overshoots and rings). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InElastic(double t) =>
		t is 0.0 or 1.0
			? t
			: -ExactMath.Exp2((10.0 * t) - 10.0) * ExactMath.Sin(((10.0 * t) - 10.75) * ELASTIC);

	/// <summary>Starts fast and slows down, elastic (a damped spring that overshoots and rings). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double OutElastic(double t) =>
		t is 0.0 or 1.0
			? t
			: (ExactMath.Exp2(-10.0 * t) * ExactMath.Sin(((10.0 * t) - 0.75) * ELASTIC)) + 1.0;

	/// <summary>Slow at both ends and fast in the middle, elastic (a damped spring that overshoots and rings). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InOutElastic(double t) =>
		t is 0.0 or 1.0 ? t
		: t < 0.5
			? -(
				ExactMath.Exp2((20.0 * t) - 10.0)
				* ExactMath.Sin(((20.0 * t) - 11.125) * ELASTIC_IN_OUT)
			) / 2.0
		: (
			ExactMath.Exp2((-20.0 * t) + 10.0)
			* ExactMath.Sin(((20.0 * t) - 11.125) * ELASTIC_IN_OUT)
			/ 2.0
		) + 1.0;

	/// <summary>Starts slowly and speeds up, bounce (like a ball that lands and rebounds). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InBounce(double t) => 1.0 - OutBounce(1.0 - t);

	/// <summary>Starts fast and slows down, bounce (like a ball that lands and rebounds). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double OutBounce(double t) => BounceTail(2.75 * t);

	/// <summary>Slow at both ends and fast in the middle, bounce (like a ball that lands and rebounds). f(0) = 0 and f(1) = 1 exactly.</summary>
	/// <param name="t">The progress, 0 at the start and 1 at the end. Not clamped.</param>
	public static double InOutBounce(double t) =>
		t < 0.5
			? (1.0 - OutBounce(1.0 - (2.0 * t))) / 2.0
			: (1.0 + OutBounce((2.0 * t) - 1.0)) / 2.0;

	private static double Square(double x) => x * x;

	private static double Cube(double x) => x * x * x;

	private static double Quart(double x) => Square(Square(x));

	private static double Quint(double x) => Quart(x) * x;

	private static double BounceTail(double s) =>
		s < 1.0 ? Square(s)
		: s < 2.0 ? Square(s - 1.5) + 0.75
		: s < 2.5 ? Square(s - 2.25) + 0.9375
		: Square(s - 2.625) + 0.984375;
}
