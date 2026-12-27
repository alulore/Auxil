namespace Auxil.Collections;

/// <summary>A saved <see cref="Graph{T}" />.</summary>
/// <param name="Items">Every item in the order they were added.</param>
/// <param name="Links">Every link.</param>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
public sealed record GraphState<T>(IReadOnlyList<T> Items, IReadOnlyList<GraphLink<T>> Links)
	where T : notnull;
