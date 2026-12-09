using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace Auxil.Collections;

/// <summary>
/// A fixed-size memory of the most recent items, newest first: the last greetings an NPC used, the last
/// places visited. Adding an item that is already remembered moves it to the newest place, so there are
/// no duplicates, and adding to a full list forgets the oldest. Use <see cref="Freshness(T)" /> to turn
/// how recent an item is into a 0 to 1 number. Not thread-safe. Operations take time proportional to the
/// capacity, which is meant to be small; <see cref="Add(T)" /> does not allocate.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
[SuppressMessage(
	"Naming",
	"CA1710:Identifiers should have correct suffix",
	Justification = "RecentList is the agreed public name: it is a list of recent items, not a general collection type."
)]
public sealed class RecentList<T> : IReadOnlyCollection<T>
{
	private readonly T[] _slots;
	private readonly IEqualityComparer<T> _comparer;
	private int _newest;

	/// <summary>Creates an empty list.</summary>
	/// <param name="capacity">How many items it remembers, at least 1.</param>
	/// <param name="comparer">Decides when two items are the same. Null uses the default comparer.</param>
	public RecentList(int capacity, IEqualityComparer<T>? comparer = null)
	{
		ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);

		_slots = new T[capacity];
		_comparer = comparer ?? EqualityComparer<T>.Default;
	}

	/// <summary>How many items it can remember.</summary>
	public int Capacity => _slots.Length;

	/// <summary>How many items it remembers now.</summary>
	public int Count { get; private set; }

	/// <summary>The most recently added item.</summary>
	/// <exception cref="InvalidOperationException">The list is empty.</exception>
	public T Newest =>
		Count > 0 ? _slots[_newest] : throw new InvalidOperationException("The list is empty.");

	/// <summary>Restores a list from a saved state.</summary>
	/// <param name="state">The state from <see cref="ToState" />.</param>
	/// <param name="comparer">Decides when two items are the same. Null uses the default comparer.</param>
	/// <exception cref="ArgumentException">The state has more items than its capacity, or repeats an item.</exception>
	public static RecentList<T> FromState(
		RecentListState<T> state,
		IEqualityComparer<T>? comparer = null
	)
	{
		ArgumentNullException.ThrowIfNull(state);

		RecentList<T> list = new(state.Capacity, comparer);

		foreach (T item in state.Items)
		{
			list.Add(item);
		}

		return list.Count == state.Items.Length
			? list
			: throw new ArgumentException(
				"The state has more items than its capacity, or repeats an item.",
				nameof(state)
			);
	}

	/// <summary>Captures the items, oldest first, and the capacity.</summary>
	public RecentListState<T> ToState() => new([.. this.Reverse()], Capacity);

	/// <summary>
	/// Remembers an item as the newest. If it is already remembered, it moves to the newest place instead
	/// of being added twice. If the list is full, the oldest item is forgotten.
	/// </summary>
	/// <param name="item">The item.</param>
	public void Add(T item)
	{
		Remove(item);

		_newest = (_newest + 1) % Capacity;
		_slots[_newest] = item;
		Count = Math.Min(Count + 1, Capacity);
	}

	/// <summary>Whether the item is remembered.</summary>
	/// <param name="item">The item.</param>
	public bool Contains(T item) => AgeOf(item) >= 0;

	/// <summary>How many items were added after this one: 0 for the newest, -1 if it is not remembered.</summary>
	/// <param name="item">The item.</param>
	public int AgeOf(T item)
	{
		for (int age = 0; age < Count; age++)
		{
			if (_comparer.Equals(_slots[SlotOf(age)], item))
			{
				return age;
			}
		}

		return -1;
	}

	/// <summary>
	/// How fresh the item is, from 1 for the newest down to <c>1 / Capacity</c> for the oldest slot, and 0 if it
	/// is not remembered: <c>1 − AgeOf(item) / Capacity</c>. Reshape it with a <c>ScoreCurve</c> or <c>Curve</c>.
	/// </summary>
	/// <param name="item">The item.</param>
	public double Freshness(T item)
	{
		int age = AgeOf(item);

		return age < 0 ? 0.0 : 1.0 - ((double)age / Capacity);
	}

	/// <summary>Forgets an item. Newer items keep their order.</summary>
	/// <param name="item">The item.</param>
	/// <returns>True if the item was remembered.</returns>
	public bool Remove(T item)
	{
		int age = AgeOf(item);

		if (age < 0)
		{
			return false;
		}

		for (int older = age; older < Count - 1; older++)
		{
			_slots[SlotOf(older)] = _slots[SlotOf(older + 1)];
		}

		Array.Clear(_slots, SlotOf(Count - 1), 1);
		Count--;

		return true;
	}

	/// <summary>Forgets every item.</summary>
	public void Clear()
	{
		Array.Clear(_slots);
		Count = 0;
		_newest = 0;
	}

	/// <summary>Lists the items from newest to oldest.</summary>
	public IEnumerator<T> GetEnumerator()
	{
		for (int age = 0; age < Count; age++)
		{
			yield return _slots[SlotOf(age)];
		}
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	private int SlotOf(int age) => (_newest - age + Capacity) % Capacity;
}
