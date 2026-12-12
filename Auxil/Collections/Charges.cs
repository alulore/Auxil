namespace Auxil.Collections;

/// <summary>
/// A number of uses where one comes back every <c>rechargeTime</c>: three retries that each come back an
/// hour after use, an API allowance of ten requests that refills one per second. Times are plain numbers
/// that you pass in, in any unit as long as every call uses the same one; nothing here reads a clock or
/// ticks.
/// </summary>
/// <remarks>
/// <para>
/// Recharging is worked out from the times you pass, so it is exact however rarely you ask. Using a charge
/// while not full does not reset the wait for the next one: with 3 charges and 1 day to recharge, using
/// all 3 at day 0 gives 1 charge at day 1, 2 at day 2 and 3 at day 3, and using one at day 2.5 still
/// brings the next charge back at day 3. The wait only starts anew when a charge is used from full.
/// </para>
/// <para>
/// Time may not go backwards: a call with a <c>now</c> earlier than the last <see cref="TryUse(double)" />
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

	/// <summary>Creates charges that start counting from <paramref name="now" />.</summary>
	/// <param name="max">The most charges it holds, at least 1.</param>
	/// <param name="rechargeTime">How long one charge takes to come back. Finite and greater than 0.</param>
	/// <param name="now">The current time. Finite.</param>
	/// <param name="start">How many charges it starts with, from 0 to <paramref name="max" />. Null starts full.</param>
	public Charges(int max, double rechargeTime, double now, int? start = null)
	{
		ArgumentOutOfRangeException.ThrowIfLessThan(max, 1);
		TimeChecks.RequireFinitePositive(rechargeTime, nameof(rechargeTime));
		TimeChecks.RequireFinite(now, nameof(now));

		int count = start ?? max;
		ArgumentOutOfRangeException.ThrowIfNegative(count, nameof(start));
		ArgumentOutOfRangeException.ThrowIfGreaterThan(count, max, nameof(start));

		Max = max;
		RechargeTime = rechargeTime;
		_count = count;
		_nextChargeAt = now + rechargeTime;
		_syncedAt = now;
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
	/// <param name="now">The current time. Finite and not before the last use or refill.</param>
	public int Available(double now) => Project(now).Count;

	/// <summary>How long until the next charge comes back, or 0 when full.</summary>
	/// <param name="now">The current time. Finite and not before the last use or refill.</param>
	public double NextChargeIn(double now)
	{
		(int count, double nextChargeAt) = Project(now);

		return count >= Max ? 0.0 : nextChargeAt - now;
	}

	/// <summary>Uses one charge if there is one.</summary>
	/// <param name="now">The current time. Finite and not before the last use or refill.</param>
	/// <returns>True if a charge was used.</returns>
	public bool TryUse(double now) => TryUse(now, 1);

	/// <summary>Uses several charges at once if all of them are ready, and otherwise uses none.</summary>
	/// <param name="now">The current time. Finite and not before the last use or refill.</param>
	/// <param name="count">How many charges to use, from 1 to <see cref="Max" />.</param>
	/// <returns>True if the charges were used.</returns>
	public bool TryUse(double now, int count)
	{
		ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(count, Max);

		(int available, double nextChargeAt) = Project(now);

		if (available < count)
		{
			Settle(now, available, nextChargeAt);

			return false;
		}

		bool wasFull = available == Max;
		Settle(now, available - count, wasFull ? now + RechargeTime : nextChargeAt);

		return true;
	}

	/// <summary>Fills every charge.</summary>
	/// <param name="now">The current time. Finite and not before the last use or refill.</param>
	public void Refill(double now)
	{
		Project(now);
		Settle(now, Max, now + RechargeTime);
	}

	private (int Count, double NextChargeAt) Project(double now)
	{
		TimeChecks.RequireFinite(now, nameof(now));

		if (now < _syncedAt)
		{
			throw new ArgumentOutOfRangeException(
				nameof(now),
				now,
				"Time cannot go back past the last use or refill."
			);
		}

		if (_count >= Max || now < _nextChargeAt)
		{
			return (_count, _nextChargeAt);
		}

		double returned = ReturnedBy(now);
		double count = Math.Min(_count + returned, Max);

		return ((int)count, _nextChargeAt + (returned * RechargeTime));
	}

	/// <summary>How many charges have come back by now, counting the one due at the next charge time.</summary>
	private double ReturnedBy(double now)
	{
		double returned = Math.Floor((now - _nextChargeAt) / RechargeTime) + 1.0;

		if (_nextChargeAt + (returned * RechargeTime) <= now)
		{
			return returned + 1.0;
		}

		return returned > 1.0 && _nextChargeAt + ((returned - 1.0) * RechargeTime) > now
			? returned - 1.0
			: returned;
	}

	private void Settle(double now, int count, double nextChargeAt)
	{
		_count = count;
		_nextChargeAt = nextChargeAt;
		_syncedAt = now;
	}
}
