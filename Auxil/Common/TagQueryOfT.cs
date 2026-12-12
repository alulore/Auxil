namespace Auxil.Common;

/// <summary>
/// A fixed rule about which tags must, may and must not be present, such as "an open issue that is not blocked".
/// Build it once with <see cref="TagQuery.Create{T}" /> and check it as often as you like with
/// <see cref="Matches(Tags{T})" />, which does not allocate. It never changes after it is built, so it can be
/// shared freely.
/// </summary>
/// <remarks>
/// A query matches when every tag of <c>all</c> is present, at least one tag of <c>any</c> is present (an
/// empty <c>any</c> asks for nothing, so it always passes), and no tag of <c>none</c> is present. A query
/// with no tags at all matches everything. A tag in both <c>all</c> and <c>none</c> can never match.
/// </remarks>
/// <typeparam name="T">The tag type.</typeparam>
[PublicAPI]
public sealed class TagQuery<T>
	where T : notnull
{
	private readonly T[] _all;
	private readonly T[] _any;
	private readonly T[] _none;

	internal TagQuery(IEnumerable<T>? all, IEnumerable<T>? any, IEnumerable<T>? none)
	{
		_all = Copy(all);
		_any = Copy(any);
		_none = Copy(none);
	}

	/// <summary>The tags that must all be present.</summary>
	public IReadOnlyList<T> All => _all;

	/// <summary>The tags of which at least one must be present; empty means no requirement.</summary>
	public IReadOnlyList<T> Any => _any;

	/// <summary>The tags that must all be absent.</summary>
	public IReadOnlyList<T> None => _none;

	/// <summary>Whether the tag collection satisfies the query.</summary>
	/// <param name="tags">The tags to check.</param>
	public bool Matches(Tags<T> tags)
	{
		ArgumentNullException.ThrowIfNull(tags);

		return HasEvery(tags, _all)
			&& HasOneOfOrNoRequirement(tags, _any)
			&& HasNoneOf(tags, _none);
	}

	private static T[] Copy(IEnumerable<T>? tags)
	{
		T[] copy = tags is null ? [] : [.. tags];

		foreach (T tag in copy)
		{
			ArgumentNullException.ThrowIfNull(tag, nameof(tags));
		}

		return copy;
	}

	private static bool HasEvery(Tags<T> tags, T[] required)
	{
		foreach (T tag in required)
		{
			if (!tags.Has(tag))
			{
				return false;
			}
		}

		return true;
	}

	private static bool HasOneOfOrNoRequirement(Tags<T> tags, T[] options)
	{
		if (options.Length == 0)
		{
			return true;
		}

		foreach (T tag in options)
		{
			if (tags.Has(tag))
			{
				return true;
			}
		}

		return false;
	}

	private static bool HasNoneOf(Tags<T> tags, T[] forbidden)
	{
		foreach (T tag in forbidden)
		{
			if (tags.Has(tag))
			{
				return false;
			}
		}

		return true;
	}
}
