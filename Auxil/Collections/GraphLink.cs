namespace Auxil.Collections;

/// <summary>One link of a <see cref="Graph{T}" />.</summary>
/// <param name="From">Where the link starts: what comes first.</param>
/// <param name="To">Where the link goes: what comes after it.</param>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
public sealed record GraphLink<T>(T From, T To)
	where T : notnull;
