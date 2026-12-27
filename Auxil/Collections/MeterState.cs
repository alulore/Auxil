namespace Auxil.Collections;

/// <summary>A saved <see cref="Meter" />.</summary>
/// <param name="Min">The lowest value.</param>
/// <param name="Max">The highest value.</param>
/// <param name="Value">The value it had at <paramref name="ChangedAt" />.</param>
/// <param name="Rate">How much the value changes per unit of time.</param>
/// <param name="ChangedAt">The time of the last change, which time may not go back past.</param>
[PublicAPI]
public sealed record MeterState(
	double Min,
	double Max,
	double Value,
	double Rate,
	double ChangedAt
);
