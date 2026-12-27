namespace Auxil.Collections;

/// <summary>
/// A number of uses where one comes back every <c>rechargeTime</c>: three retries that each come back an
/// hour after use, an API allowance of ten requests that refills one per second. It never reads a clock or
/// ticks: you keep a <c>currentTime</c> number, count it up yourself and pass it in, in any unit (seconds,
/// turns, days) as long as every call uses the same one.
/// </summary>
/// <example>
/// <code>
/// double currentTime = 0;
/// Charges dashes = new(max: 3, rechargeTime: 2, currentTime);
///
/// currentTime += delta;                    // every frame, or += 1 every turn
/// bool dashed = dashes.TryUse(currentTime);
/// int left = dashes.Available(currentTime);
/// </code>
/// </example>
/// <remarks>
/// <para>
/// Recharging is worked out from the times you pass, so it is exact however rarely you ask. Using a charge
/// while not full does not reset the wait for the next one: with 3 charges and 1 day to recharge, using
/// all 3 at day 0 gives 1 charge at day 1, 2 at day 2 and 3 at day 3, and using one at day 2.5 still
/// brings the next charge back at day 3. The wait only starts anew when a charge is used from full.
/// </para>
/// <para>
/// Time may not go backwards: a call with a <c>currentTime</c> earlier than the last <see cref="TryUse(double)" />
/// or <see cref="Refill(double)" /> throws. <see cref="Available(double)" /> and
/// <see cref="NextChargeIn(double)" /> only read, so they can be asked about any later time. Not thread-safe.
/// </para>
/// </remarks>
[PublicAPI]
public sealed class Charges
{
	private int _count;
	private double _nextChargeAt;
	private double _syncedAt;

	/// <summary>Creates charges that start counting from <paramref name="currentTime" />.</summary>
	/// <param name="max">The most charges it holds, at least 1.</param>
	/// <param name="rechargeTime">How long one charge takes to come back. Finite and greater than 0.</param>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite.</param>
	/// <param name="start">How many charges it starts with, from 0 to <paramref name="max" />. Null starts full.</param>
	public Charges(int max, double rechargeTime, double currentTime, int? start = null)
	{
		ArgumentOutOfRangeException.ThrowIfLessThan(max, 1);
		TimeChecks.RequireFinitePositive(rechargeTime, nameof(rechargeTime));
		TimeChecks.RequireFinite(currentTime, nameof(currentTime));

		int count = start ?? max;
		ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(start));
		ArgumentOutOfRangeException.ThrowIfGreaterThan(count, max, nameof(start));

		Max = max;
		RechargeTime = rechargeTime;
		_count = count;
		_nextChargeAt = currentTime + rechargeTime;
		_syncedAt = currentTime;
	}

	/// <summary>The most charges it holds.</summary>
	public int Max { get; }

	/// <summary>How long one charge takes to come back.</summary>
	public double RechargeTime { get; }

	/// <summary>Restores charges from a saved state.</summary>
	/// <param name="state">The state from <see cref="ToState" />.</param>
	public static Charges FromState(ChargesState state)
	{
		ArgumentNullException.ThrowIfNull(state);

		Charges charges = new(state.Max, state.RechargeTime, state.SyncedAt, state.Count);
		TimeChecks.RequireFinite(state.NextChargeAt, nameof(state));
		charges._nextChargeAt = state.NextChargeAt;

		return charges;
	}

	/// <summary>Captures the charges as of the last use or refill.</summary>
	public ChargesState ToState() => new(Max, RechargeTime, _count, _nextChargeAt, _syncedAt);

	/// <summary>How many charges are ready at the given time.</summary>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite and not before the last use or refill.</param>
	public int Available(double currentTime) => Project(currentTime).Count;

	/// <summary>How long until the next charge comes back, or 0 when full.</summary>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite and not before the last use or refill.</param>
	public double NextChargeIn(double currentTime)
	{
		(int count, double nextChargeAt) = Project(currentTime);

		return count >= Max ? 0.0 : nextChargeAt - currentTime;
	}

	/// <summary>Uses one charge if there is one.</summary>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite and not before the last use or refill.</param>
	/// <returns>True if a charge was used.</returns>
	public bool TryUse(double currentTime) => TryUse(currentTime, 1);

	/// <summary>Uses several charges at once if all of them are ready, and otherwise uses none.</summary>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite and not before the last use or refill.</param>
	/// <param name="count">How many charges to use, from 1 to <see cref="Max" />.</param>
	/// <returns>True if the charges were used.</returns>
	public bool TryUse(double currentTime, int count)
	{
		ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(count, Max);

		(int available, double nextChargeAt) = Project(currentTime);

		if (available < count)
		{
			Settle(currentTime, available, nextChargeAt);

			return false;
		}

		bool wasFull = available == Max;
		Settle(currentTime, available - count, wasFull ? currentTime + RechargeTime : nextChargeAt);

		return true;
	}

	/// <summary>Fills every charge.</summary>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite and not before the last use or refill.</param>
	public void Refill(double currentTime)
	{
		Project(currentTime);
		Settle(currentTime, Max, currentTime + RechargeTime);
	}

	private (int Count, double NextChargeAt) Project(double currentTime)
	{
		TimeChecks.RequireFinite(currentTime, nameof(currentTime));

		if (currentTime < _syncedAt)
		{
			throw new ArgumentOutOfRangeException(
				nameof(currentTime),
				currentTime,
				"Time cannot go back past the last use or refill."
			);
		}

		if (_count >= Max || currentTime < _nextChargeAt)
		{
			return (_count, _nextChargeAt);
		}

		double returned = ReturnedBy(currentTime);
		double count = Math.Min(_count + returned, Max);

		return ((int)count, _nextChargeAt + (returned * RechargeTime));
	}

	/// <summary>How many charges have come back by now, counting the one due at the next charge time.</summary>
	private double ReturnedBy(double currentTime)
	{
		double returned = Math.Floor((currentTime - _nextChargeAt) / RechargeTime) + 1.0;

		if (_nextChargeAt + (returned * RechargeTime) <= currentTime)
		{
			return returned + 1.0;
		}

		return returned > 1.0 && _nextChargeAt + ((returned - 1.0) * RechargeTime) > currentTime
			? returned - 1.0
			: returned;
	}

	private void Settle(double currentTime, int count, double nextChargeAt)
	{
		_count = count;
		_nextChargeAt = nextChargeAt;
		_syncedAt = currentTime;
	}
}
