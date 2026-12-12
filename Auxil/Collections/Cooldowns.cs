namespace Auxil.Collections;

/// <summary>
/// Keeps track of things that cannot happen again for a while, such as "do not send this user another
/// reminder for 3 more days". Times are plain numbers that you pass in, in any unit (days, seconds, turns) as long
/// as every call uses the same one; nothing here reads a clock. A cooldown that was started and has
/// ended stays stored until <see cref="RemoveExpired(double)" /> is called. Not thread-safe.
/// </summary>
/// <typeparam name="TKey">The key type, such as a user id, a topic or a pair of them.</typeparam>
[PublicAPI]
public sealed class Cooldowns<TKey>
	where TKey : notnull
{
	private readonly Dictionary<TKey, double> _endTimes;

	/// <summary>Creates a set with no cooldowns.</summary>
	/// <param name="comparer">Decides when two keys are the same. Null uses the default comparer.</param>
	public Cooldowns(IEqualityComparer<TKey>? comparer = null)
	{
		_endTimes = [with(comparer)];
	}

	/// <summary>Restores a set from a saved state.</summary>
	/// <param name="state">The state from <see cref="ToState" />.</param>
	/// <param name="comparer">Decides when two keys are the same. Null uses the default comparer.</param>
	public static Cooldowns<TKey> FromState(
		CooldownsState<TKey> state,
		IEqualityComparer<TKey>? comparer = null
	)
	{
		ArgumentNullException.ThrowIfNull(state);

		Cooldowns<TKey> cooldowns = new(comparer);

		foreach ((TKey key, double endTime) in state.EndTimes)
		{
			TimeChecks.RequireFinite(endTime, nameof(state));
			cooldowns._endTimes[key] = endTime;
		}

		return cooldowns;
	}

	/// <summary>Captures every stored cooldown, including ones that have ended but are not yet removed.</summary>
	public CooldownsState<TKey> ToState() => new(new Dictionary<TKey, double>(_endTimes));

	/// <summary>Starts a cooldown. Starting a key that already has one replaces it.</summary>
	/// <param name="key">The key.</param>
	/// <param name="now">The current time. Finite.</param>
	/// <param name="duration">How long the cooldown lasts. Finite and not negative.</param>
	public void Start(TKey key, double now, double duration)
	{
		TimeChecks.RequireFinite(now, nameof(now));
		TimeChecks.RequireFiniteNotNegative(duration, nameof(duration));

		_endTimes[key] = now + duration;
	}

	/// <summary>
	/// Whether the key can be used: true if it never started or has ended. A cooldown is ready exactly at
	/// its end time.
	/// </summary>
	/// <param name="key">The key.</param>
	/// <param name="now">The current time. Finite.</param>
	public bool IsReady(TKey key, double now) => Remaining(key, now) == 0.0;

	/// <summary>How much time is left on the key's cooldown, or 0 when it is ready.</summary>
	/// <param name="key">The key.</param>
	/// <param name="now">The current time. Finite.</param>
	public double Remaining(TKey key, double now)
	{
		TimeChecks.RequireFinite(now, nameof(now));

		return _endTimes.TryGetValue(key, out double endTime) ? Math.Max(0.0, endTime - now) : 0.0;
	}

	/// <summary>Ends the key's cooldown now, so it is ready.</summary>
	/// <param name="key">The key.</param>
	public void Clear(TKey key) => _endTimes.Remove(key);

	/// <summary>Ends every cooldown.</summary>
	public void ClearAll() => _endTimes.Clear();

	/// <summary>Forgets every cooldown that has ended, so a long-running process does not keep them forever.</summary>
	/// <param name="now">The current time. Finite.</param>
	public void RemoveExpired(double now)
	{
		TimeChecks.RequireFinite(now, nameof(now));

		foreach (
			TKey key in _endTimes.Where(pair => pair.Value <= now).Select(pair => pair.Key).ToList()
		)
		{
			_endTimes.Remove(key);
		}
	}
}
