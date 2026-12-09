namespace Auxil.Collections;

/// <summary>A saved <see cref="RecentList{T}" />.</summary>
/// <param name="Items">The remembered items, oldest first.</param>
/// <param name="Capacity">How many items the list can remember.</param>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
public sealed record RecentListState<T>(T[] Items, int Capacity);
