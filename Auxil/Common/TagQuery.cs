namespace Auxil.Common;

/// <summary>Builds <see cref="TagQuery{T}" /> values, so the tag type is inferred from the lists.</summary>
[PublicAPI]
public static class TagQuery
{
	/// <summary>
	/// Builds a query once, to check against many tag collections. Leave a list out, or pass null or an
	/// empty list, for no requirement of that kind.
	/// </summary>
	/// <typeparam name="T">The tag type.</typeparam>
	/// <param name="all">Tags that must all be present.</param>
	/// <param name="any">Tags of which at least one must be present. No tags means no requirement.</param>
	/// <param name="none">Tags that must all be absent.</param>
	public static TagQuery<T> Create<T>(
		IEnumerable<T>? all = null,
		IEnumerable<T>? any = null,
		IEnumerable<T>? none = null
	)
		where T : notnull => new(all, any, none);
}
