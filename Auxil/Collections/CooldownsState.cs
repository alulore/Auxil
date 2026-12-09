namespace Auxil.Collections;

/// <summary>A saved <see cref="Cooldowns{TKey}" />.</summary>
/// <param name="EndTimes">The time each remembered cooldown ends, by key.</param>
/// <typeparam name="TKey">The key type.</typeparam>
[PublicAPI]
public sealed record CooldownsState<TKey>(IReadOnlyDictionary<TKey, double> EndTimes)
	where TKey : notnull;
