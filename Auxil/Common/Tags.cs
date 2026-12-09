namespace Auxil.Common;

/// <summary>
/// A collection of tags that can behave as a set (each tag is there or not) or as a multiset (each tag
/// has a count), such as "asleep" or "wounded x3". Tags are compared with the comparer given at
/// creation, which is the default equality of the tag type unless you pass one. Not thread-safe.
/// </summary>
/// <remarks>
/// Listing and saving give the tags in the order they were first added; a tag that was removed and added
/// again counts as new. The tags are never ordered by the dictionary behind them, so the result is the
/// same on every run.
/// </remarks>
/// <typeparam name="T">The tag type.</typeparam>
[PublicAPI]
public sealed class Tags<T>
	where T : notnull
{
	private readonly Dictionary<T, TagSlot> _slots;
	private long _nextOrder;

	/// <summary>Creates a tag collection with the given stackability.</summary>
	/// <param name="stackable">Whether duplicate tags accumulate a count.</param>
	/// <param name="comparer">Decides when two tags are the same. Null uses the default comparer.</param>
	public Tags(bool stackable = false, IEqualityComparer<T>? comparer = null)
	{
		IsStackable = stackable;
		_slots = [with(comparer)];
	}

	/// <summary>Whether duplicate tags accumulate a count instead of being rejected.</summary>
	public bool IsStackable { get; }

	/// <summary>How many different tags are present, however often each is stacked.</summary>
	public int DistinctCount => _slots.Count;

	/// <summary>Creates a tag collection that rejects duplicate tags.</summary>
	/// <param name="comparer">Decides when two tags are the same. Null uses the default comparer.</param>
	public static Tags<T> Unique(IEqualityComparer<T>? comparer = null) => new(false, comparer);

	/// <summary>Creates a tag collection that counts duplicate tags.</summary>
	/// <param name="comparer">Decides when two tags are the same. Null uses the default comparer.</param>
	public static Tags<T> Stackable(IEqualityComparer<T>? comparer = null) => new(true, comparer);

	/// <summary>Restores a collection from a saved state, with the same tags, counts and order.</summary>
	/// <param name="state">The state from <see cref="ToState" />.</param>
	/// <param name="comparer">Decides when two tags are the same. Null uses the default comparer.</param>
	public static Tags<T> FromState(TagsState<T> state, IEqualityComparer<T>? comparer = null)
	{
		ArgumentNullException.ThrowIfNull(state);

		Tags<T> tags = new(state.IsStackable, comparer);

		foreach ((T tag, int count) in state.Entries)
		{
			ArgumentNullException.ThrowIfNull(tag, nameof(state));
			tags.Restore(tag, count);
		}

		return tags;
	}

	/// <summary>Captures every tag with its count, in the order the tags were first added.</summary>
	public TagsState<T> ToState() =>
		new(
			IsStackable,
			[
				.. _slots
					.OrderBy(pair => pair.Value.Order)
					.Select(pair => new TagCount<T>(pair.Key, pair.Value.Count)),
			]
		);

	/// <summary>Lists the tags present, each once, in the order they were first added.</summary>
	public T[] ToArray() => [.. _slots.OrderBy(pair => pair.Value.Order).Select(pair => pair.Key)];

	/// <summary>
	/// Adds a tag. A unique collection rejects a tag it already has. A stackable one counts it up, until
	/// the count reaches <see cref="int.MaxValue" />, where it stops and rejects further adds instead of
	/// wrapping around to a negative count.
	/// </summary>
	/// <param name="tag">The tag to add.</param>
	/// <returns>True if the collection changed.</returns>
	public bool Add(T tag)
	{
		ArgumentNullException.ThrowIfNull(tag);

		if (!_slots.TryGetValue(tag, out TagSlot slot))
		{
			_slots[tag] = new TagSlot(1, _nextOrder++);

			return true;
		}

		if (!IsStackable || slot.Count == int.MaxValue)
		{
			return false;
		}

		_slots[tag] = slot with { Count = slot.Count + 1 };

		return true;
	}

	/// <summary>Consumes one occurrence of the tag, removing it when its count reaches zero.</summary>
	/// <param name="tag">The tag to consume.</param>
	/// <returns>True if the tag was present.</returns>
	public bool Consume(T tag)
	{
		ArgumentNullException.ThrowIfNull(tag);

		if (!_slots.TryGetValue(tag, out TagSlot slot))
		{
			return false;
		}

		if (IsStackable && slot.Count > 1)
		{
			_slots[tag] = slot with { Count = slot.Count - 1 };

			return true;
		}

		return _slots.Remove(tag);
	}

	/// <summary>Returns how many occurrences of the tag are present.</summary>
	/// <param name="tag">The tag to count.</param>
	public int Count(T tag)
	{
		ArgumentNullException.ThrowIfNull(tag);

		return _slots.TryGetValue(tag, out TagSlot slot) ? slot.Count : 0;
	}

	/// <summary>Removes all tags.</summary>
	public void Reset() => _slots.Clear();

	/// <summary>Removes the tag entirely, whatever its count.</summary>
	/// <param name="tag">The tag to remove.</param>
	/// <returns>True if the tag was present.</returns>
	public bool Remove(T tag)
	{
		ArgumentNullException.ThrowIfNull(tag);

		return _slots.Remove(tag);
	}

	/// <summary>Whether the tag is present.</summary>
	/// <param name="tag">The tag to check.</param>
	public bool Has(T tag)
	{
		ArgumentNullException.ThrowIfNull(tag);

		return _slots.ContainsKey(tag);
	}

	/// <summary>Whether every given tag is present. No tags means true.</summary>
	/// <param name="tags">The tags that must all be present.</param>
	public bool HasAll(IEnumerable<T> tags)
	{
		ArgumentNullException.ThrowIfNull(tags);

		return tags.All(Has);
	}

	/// <summary>Whether at least one of the given tags is present. No tags means no requirement, which is true.</summary>
	/// <param name="tags">The tags of which one must be present.</param>
	public bool HasAny(IEnumerable<T> tags)
	{
		ArgumentNullException.ThrowIfNull(tags);

		return !tags.Any() || tags.Any(Has);
	}

	/// <summary>Whether none of the given tags is present. No tags means true.</summary>
	/// <param name="tags">The tags that must all be absent.</param>
	public bool HasNone(IEnumerable<T> tags)
	{
		ArgumentNullException.ThrowIfNull(tags);

		return !tags.Any(Has);
	}

	/// <summary>
	/// Whether the tags satisfy all three rules at once: every tag of <paramref name="all" /> is present, at
	/// least one tag of <paramref name="any" /> is present, and no tag of <paramref name="none" /> is
	/// present. Null or empty means no requirement of that kind, so an empty <paramref name="any" /> passes.
	/// To check the same rule many times, build a <see cref="TagQuery{T}" /> once instead.
	/// </summary>
	/// <param name="all">Tags that must all be present.</param>
	/// <param name="any">Tags of which at least one must be present.</param>
	/// <param name="none">Tags that must all be absent.</param>
	public bool Matches(
		IEnumerable<T>? all = null,
		IEnumerable<T>? any = null,
		IEnumerable<T>? none = null
	) =>
		(all is null || HasAll(all))
		&& (any is null || HasAny(any))
		&& (none is null || HasNone(none));

	private void Restore(T tag, int count)
	{
		if (count < 1 || (!IsStackable && count > 1))
		{
			throw new ArgumentException(
				$"The tag '{tag}' has the count {count}, but a {(IsStackable ? "stackable" : "unique")} collection needs {(IsStackable ? "at least 1" : "exactly 1")}.",
				nameof(tag)
			);
		}

		if (!_slots.TryAdd(tag, new TagSlot(count, _nextOrder)))
		{
			throw new ArgumentException($"The tag '{tag}' is listed twice.", nameof(tag));
		}

		_nextOrder++;
	}

	private readonly record struct TagSlot(int Count, long Order);
}
