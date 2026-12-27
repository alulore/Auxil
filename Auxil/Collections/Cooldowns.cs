namespace Auxil.Collections;

/// <summary>
/// Keeps track of things that cannot happen again for a while, such as "do not send this user another
/// reminder for 3 more days". It never reads a clock: you keep a <c>currentTime</c> number, count it up yourself and
/// pass it in, in any unit (seconds, turns, days) as long as every call uses the same one. A cooldown that was
/// started and has ended stays stored until <see cref="RemoveExpired(double)" /> is called. Not thread-safe.
/// </summary>
/// <example>
/// <code>
/// double currentTime = 0;
/// Cooldowns&lt;string&gt; spells = new();
/// spells.Start("fireball", currentTime, duration: 3);
///
/// currentTime += delta;                    // every frame, or += 1 every turn
/// bool ready = spells.IsReady("fireball", currentTime);
/// </code>
/// </example>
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
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite.</param>
	/// <param name="duration">How long the cooldown lasts. Finite and not negative.</param>
	public void Start(TKey key, double currentTime, double duration)
	{
		TimeChecks.RequireFinite(currentTime, nameof(currentTime));
		TimeChecks.RequireFiniteNotNegative(duration, nameof(duration));

		_endTimes[key] = currentTime + duration;
	}

	/// <summary>
	/// Whether the key can be used: true if it never started or has ended. A cooldown is ready exactly at
	/// its end time.
	/// </summary>
	/// <param name="key">The key.</param>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite.</param>
	public bool IsReady(TKey key, double currentTime) => Remaining(key, currentTime) == 0.0;

	/// <summary>How much time is left on the key's cooldown, or 0 when it is ready.</summary>
	/// <param name="key">The key.</param>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite.</param>
	public double Remaining(TKey key, double currentTime)
	{
		TimeChecks.RequireFinite(currentTime, nameof(currentTime));

		return _endTimes.TryGetValue(key, out double endTime)
			? Math.Max(0.0, endTime - currentTime)
			: 0.0;
	}

	/// <summary>Ends the key's cooldown now, so it is ready.</summary>
	/// <param name="key">The key.</param>
	public void Clear(TKey key) => _endTimes.Remove(key);

	/// <summary>Ends every cooldown.</summary>
	public void ClearAll() => _endTimes.Clear();

	/// <summary>Forgets every cooldown that has ended, so a long-running process does not keep them forever.</summary>
	/// <param name="currentTime">The time in your own app or game: a number you keep and count up yourself, such as the seconds played so far (<c>currentTime += delta;</c> each frame) or the turn number (<c>currentTime += 1;</c> each turn). It is not read from a clock. Finite.</param>
	public void RemoveExpired(double currentTime)
	{
		TimeChecks.RequireFinite(currentTime, nameof(currentTime));

		foreach (
			TKey key in _endTimes
				.Where(pair => pair.Value <= currentTime)
				.Select(pair => pair.Key)
				.ToList()
		)
		{
			_endTimes.Remove(key);
		}
	}
}
