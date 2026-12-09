namespace Auxil.Collections;

/// <summary>One scheduled item of a <see cref="Timeline{T}" />.</summary>
/// <param name="Time">When the item is due.</param>
/// <param name="Sequence">The number of the add that scheduled the item; it breaks ties between items due at the same time.</param>
/// <param name="Item">The item.</param>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
public readonly record struct TimelineEntry<T>(double Time, long Sequence, T Item);
