namespace Auxil.Collections;

/// <summary>A saved <see cref="Charges" />.</summary>
/// <param name="Max">The most charges it holds.</param>
/// <param name="RechargeTime">How long one charge takes to come back.</param>
/// <param name="Count">How many charges it held at <paramref name="SyncedAt" />.</param>
/// <param name="NextChargeAt">The time the next charge comes back. Meaningless when full.</param>
/// <param name="SyncedAt">The time of the last use or refill, which time may not go back past.</param>
[PublicAPI]
public sealed record ChargesState(
	int Max,
	double RechargeTime,
	int Count,
	double NextChargeAt,
	double SyncedAt
);
