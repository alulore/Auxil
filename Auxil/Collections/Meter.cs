namespace Auxil.Collections;

/// <summary>
/// A number between a minimum and a maximum that fills or drains by itself, such as stamina that comes back,
/// hunger that grows or fuel that burns. It never reads a clock or ticks: you keep a <c>currentTime</c> number,
/// count it up yourself and pass it in, in any unit (seconds, turns, days) as long as every call uses the same one.
/// </summary>
/// <remarks>
/// <para>
/// The meter stores its value at the last change and works out the rest from the time you pass, so it is exact
/// however rarely you ask, and reading it never changes it. For whole uses that come back one by one, use
/// <see cref="Charges" />.
/// </para>
/// <para>
/// Time may not go backwards: a <c>currentTime</c> earlier than the last change throws. A change is a call that
/// spends, takes, adds, or sets the rate or the range. Not thread-safe.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// double currentTime = 0;
/// Meter stamina = new(min: 0, max: 100, value: 40, rate: 5, currentTime);
///
/// currentTime += delta;                    // every frame, or += 1 every turn
/// double shown = stamina.ValueAt(currentTime);
/// bool jumped = stamina.TrySpend(30, currentTime);
/// </code>
/// </example>
[PublicAPI]
public sealed class Meter
{
	private double _value;
	private double _changedAt;

	/// <summary>Creates a meter that starts filling or draining from <paramref name="currentTime" />.</summary>
	/// <param name="min">The lowest value. Finite.</param>
	/// <param name="max">The highest value. Finite and above <paramref name="min" />.</param>
	/// <param name="value">The value it starts with, from <paramref name="min" /> to <paramref name="max" />.</param>
	/// <param name="rate">How much the value changes per unit of time: above 0 fills, below 0 drains, 0 stays put. Finite.</param>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite.</param>
	public Meter(double min, double max, double value, double rate, double currentTime)
	{
		RequireRange(min, max);
		TimeChecks.RequireFinite(value, nameof(value));
		ArgumentOutOfRangeException.ThrowIfLessThan(value, min);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(value, max);
		TimeChecks.RequireFinite(rate, nameof(rate));
		TimeChecks.RequireFinite(currentTime, nameof(currentTime));

		Min = min;
		Max = max;
		Rate = rate;
		_value = value;
		_changedAt = currentTime;
	}

	/// <summary>The lowest value.</summary>
	public double Min { get; private set; }

	/// <summary>The highest value.</summary>
	public double Max { get; private set; }

	/// <summary>How much the value changes per unit of time: above 0 fills, below 0 drains.</summary>
	public double Rate { get; private set; }

	/// <summary>Restores a meter from a saved state.</summary>
	/// <param name="state">The state from <see cref="ToState" />.</param>
	public static Meter FromState(MeterState state)
	{
		ArgumentNullException.ThrowIfNull(state);

		return new Meter(state.Min, state.Max, state.Value, state.Rate, state.ChangedAt);
	}

	/// <summary>Captures the meter as of the last change. Save your <c>currentTime</c> with it.</summary>
	public MeterState ToState() => new(Min, Max, _value, Rate, _changedAt);

	/// <summary>The value at the given time.</summary>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite and not before the last change.</param>
	public double ValueAt(double currentTime)
	{
		RequireNotBeforeChange(currentTime);

		return Project(currentTime);
	}

	/// <summary>How full the meter is at the given time, from 0 at the minimum to 1 at the maximum, such as for a bar on screen.</summary>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite and not before the last change.</param>
	public double FractionAt(double currentTime) =>
		((ValueAt(currentTime) / 2.0) - (Min / 2.0)) / ((Max / 2.0) - (Min / 2.0));

	/// <summary>
	/// How long until the value gets to a target if nothing else changes: 0 when it is there already, and null when it
	/// never will be, because it moves the other way, stands still or stops at the end of the range first. Waiting
	/// this long is always enough: at <c>currentTime</c> plus the result, the value has reached the target.
	/// </summary>
	/// <param name="target">The value to wait for. Finite.</param>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite and not before the last change.</param>
	public double? TimeUntil(double target, double currentTime)
	{
		TimeChecks.RequireFinite(target, nameof(target));
		double value = ValueAt(currentTime);

		if (value.Equals(target))
		{
			return 0.0;
		}

		bool isAhead = Rate > 0.0 ? target > value : Rate < 0.0 && target < value;

		return isAhead && target >= Min && target <= Max
			? WaitFor(target, value, currentTime)
			: null;
	}

	/// <summary>Spends an amount if the meter holds enough, and otherwise spends nothing, such as the cost of a spell.</summary>
	/// <param name="amount">How much to spend. Finite and not negative.</param>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite and not before the last change.</param>
	/// <returns>True if the amount was spent.</returns>
	public bool TrySpend(double amount, double currentTime)
	{
		TimeChecks.RequireFiniteNotNegative(amount, nameof(amount));
		double left = ValueAt(currentTime) - amount;

		if (left < Min)
		{
			return false;
		}

		Settle(left, currentTime);

		return true;
	}

	/// <summary>Takes an amount, or whatever is left when the meter holds less, such as damage.</summary>
	/// <param name="amount">How much to take. Finite and not negative.</param>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite and not before the last change.</param>
	/// <returns>How much was taken.</returns>
	public double Take(double amount, double currentTime)
	{
		TimeChecks.RequireFiniteNotNegative(amount, nameof(amount));
		double value = ValueAt(currentTime);
		double taken = Math.Min(amount, value - Min);
		Settle(amount >= value - Min ? Min : value - amount, currentTime);

		return taken;
	}

	/// <summary>Adds an amount, or as much as fits below the maximum, such as healing.</summary>
	/// <param name="amount">How much to add. Finite and not negative.</param>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite and not before the last change.</param>
	/// <returns>How much was added.</returns>
	public double Add(double amount, double currentTime)
	{
		TimeChecks.RequireFiniteNotNegative(amount, nameof(amount));
		double value = ValueAt(currentTime);
		double added = Math.Min(amount, Max - value);
		Settle(amount >= Max - value ? Max : value + amount, currentTime);

		return added;
	}

	/// <summary>Changes how fast the meter fills or drains from now on. What it gained or lost before stays.</summary>
	/// <param name="rate">How much the value changes per unit of time: above 0 fills, below 0 drains, 0 stays put. Finite.</param>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite and not before the last change.</param>
	public void SetRate(double rate, double currentTime)
	{
		TimeChecks.RequireFinite(rate, nameof(rate));

		Settle(ValueAt(currentTime), currentTime);
		Rate = rate;
	}

	/// <summary>Changes the lowest and highest value. A value outside the new range moves to its nearest end.</summary>
	/// <param name="min">The lowest value. Finite.</param>
	/// <param name="max">The highest value. Finite and above <paramref name="min" />.</param>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite and not before the last change.</param>
	public void SetRange(double min, double max, double currentTime)
	{
		RequireRange(min, max);

		Settle(Math.Clamp(ValueAt(currentTime), min, max), currentTime);
		Min = min;
		Max = max;
	}

	private static void RequireRange(double min, double max)
	{
		TimeChecks.RequireFinite(min, nameof(min));
		TimeChecks.RequireFinite(max, nameof(max));
		ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(max, min);
	}

	private void RequireNotBeforeChange(double currentTime)
	{
		TimeChecks.RequireFinite(currentTime, nameof(currentTime));

		if (currentTime < _changedAt)
		{
			throw new ArgumentOutOfRangeException(
				nameof(currentTime),
				currentTime,
				"Time cannot go back past the last change."
			);
		}
	}

	private double Project(double time) =>
		Rate.Equals(0.0) ? _value : Math.Clamp(_value + (Rate * (time - _changedAt)), Min, Max);

	/// <summary>The wait worked out by division, made longer by the smallest steps that matter when rounding left it just short.</summary>
	private double? WaitFor(double target, double value, double currentTime)
	{
		double wait = (target - value) / Rate;
		double scale = Math.Max(Math.Abs(currentTime), wait);
		double step = Math.BitIncrement(scale) - scale;

		while (double.IsFinite(currentTime + wait))
		{
			double reached = Project(currentTime + wait);

			if (Rate > 0.0 ? reached >= target : reached <= target)
			{
				return wait;
			}

			wait += step;
			step *= 2.0;
		}

		return null;
	}

	private void Settle(double value, double currentTime)
	{
		_value = value;
		_changedAt = currentTime;
	}
}
