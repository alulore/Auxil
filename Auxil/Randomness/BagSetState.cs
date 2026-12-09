namespace Auxil.Randomness;

/// <summary>A saved <see cref="BagSet{TKey, T}" />.</summary>
/// <param name="Bags">The saved bag of every key in use.</param>
/// <typeparam name="TKey">The key type.</typeparam>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
public sealed record BagSetState<TKey, T>(IReadOnlyDictionary<TKey, BagSetEntry<T>> Bags)
	where TKey : notnull;
