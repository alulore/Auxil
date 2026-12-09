namespace Auxil.Common;

/// <summary>One tag of a saved <see cref="Tags{T}" /> and how many of it are present.</summary>
/// <param name="Tag">The tag.</param>
/// <param name="Count">How many occurrences are present: at least 1, and exactly 1 in a unique collection.</param>
/// <typeparam name="T">The tag type.</typeparam>
[PublicAPI]
public readonly record struct TagCount<T>(T Tag, int Count)
	where T : notnull;
