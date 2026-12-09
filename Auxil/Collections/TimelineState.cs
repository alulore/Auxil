namespace Auxil.Collections;

/// <summary>A saved <see cref="Timeline{T}" />.</summary>
/// <param name="Entries">The scheduled items, in the order they will be handed out.</param>
/// <param name="NextSequence">The number the next add will get. It never goes back, even after items are taken, so old handles cannot cancel new items.</param>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
public sealed record TimelineState<T>(TimelineEntry<T>[] Entries, long NextSequence);
