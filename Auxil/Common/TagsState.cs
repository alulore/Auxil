namespace Auxil.Common;

/// <summary>A saved <see cref="Tags{T}" />.</summary>
/// <param name="IsStackable">Whether duplicate tags accumulate a count.</param>
/// <param name="Entries">The tags with their counts, in the order they were first added.</param>
/// <typeparam name="T">The tag type.</typeparam>
[PublicAPI]
public sealed record TagsState<T>(bool IsStackable, TagCount<T>[] Entries)
	where T : notnull;
