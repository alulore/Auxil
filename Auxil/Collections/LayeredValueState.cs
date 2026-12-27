namespace Auxil.Collections;

/// <summary>A saved <see cref="LayeredValue{TKey}" />.</summary>
/// <param name="Base">The number before any layer.</param>
/// <param name="Layers">Every stored layer in the order they were added, including ones that have ended but are not yet removed.</param>
/// <typeparam name="TKey">The key type.</typeparam>
[PublicAPI]
public sealed record LayeredValueState<TKey>(double Base, IReadOnlyList<ValueLayer<TKey>> Layers)
	where TKey : notnull;
