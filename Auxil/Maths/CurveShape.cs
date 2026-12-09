namespace Auxil.Maths;

/// <summary>How a <see cref="Curve" /> joins its points.</summary>
[PublicAPI]
public enum CurveShape
{
	/// <summary>Straight lines between points.</summary>
	Linear,

	/// <summary>A smooth line through the points that never overshoots between them (monotone cubic Hermite, Fritsch and Carlson).</summary>
	Smooth,

	/// <summary>Holds each point's value until the next point, so the value jumps at each point.</summary>
	Step,
}
