namespace Auxil.Collections;

/// <summary>
/// Items scheduled for a time, handed out in time order when they are due, such as "Maren's market
/// stall opens at 8.0" or "the storm arrives on day 12". Times are plain numbers that you pass in, in any
/// unit (days, seconds, turns) as long as every call uses the same one; nothing here reads a clock.
/// </summary>
/// <remarks>
/// <para>
/// Items due at the same time come out in the order they were added. Adding is O(log n), as is cancelling
/// and taking each due item. A cancelled item is removed at once, so a timeline does not hold on to
/// memory for items that will never come out.
/// </para>
/// <para>
/// The timeline does not remember what time it is. <see cref="TakeDue(double)" /> hands out everything
/// that is due at or before the time you pass, and that is all: asking with an earlier time than last
/// time is allowed and simply finds nothing new, and an item added with a time in the past is due at the
/// next take. Not thread-safe.
/// </para>
/// </remarks>
/// <typeparam name="T">The item type.</typeparam>
[PublicAPI]
public sealed class Timeline<T>
{
	private readonly List<TimelineEntry<T>> _heap = [];
	private readonly Dictionary<long, int> _positions = [];
	private long _nextSequence;

	/// <summary>How many items are scheduled and not yet taken or cancelled.</summary>
	public int Count => _heap.Count;

	/// <summary>The time of the next item to come out, or null when nothing is scheduled.</summary>
	public double? NextTime => _heap.Count == 0 ? null : _heap[0].Time;

	/// <summary>How many items the timeline keeps track of internally; the same as <see cref="Count" />, which tests rely on.</summary>
	internal int TrackedCount => _positions.Count;

	/// <summary>Restores a timeline from a saved state. Order, ties and the add counter are the same as when it was saved.</summary>
	/// <param name="state">The state from <see cref="ToState" />.</param>
	public static Timeline<T> FromState(TimelineState<T> state)
	{
		ArgumentNullException.ThrowIfNull(state);

		Timeline<T> timeline = new() { _nextSequence = state.NextSequence };
		TimelineEntry<T>[] sorted =
		[
			.. state.Entries.OrderBy(entry => entry.Time).ThenBy(entry => entry.Sequence),
		];

		foreach (TimelineEntry<T> entry in sorted)
		{
			TimeChecks.RequireFinite(entry.Time, nameof(state));
			timeline.Restore(entry, state.NextSequence);
		}

		return timeline;
	}

	/// <summary>Captures every scheduled item in the order it will come out, and the add counter.</summary>
	public TimelineState<T> ToState() =>
		new([.. _heap.OrderBy(entry => entry.Time).ThenBy(entry => entry.Sequence)], _nextSequence);

	/// <summary>Schedules an item.</summary>
	/// <param name="time">When the item is due. Finite; may be in the past.</param>
	/// <param name="item">The item.</param>
	/// <returns>A handle to cancel the item with.</returns>
	public TimelineHandle Add(double time, T item)
	{
		TimeChecks.RequireFinite(time, nameof(time));

		long sequence = _nextSequence++;
		Push(new TimelineEntry<T>(time, sequence, item));

		return new TimelineHandle(sequence);
	}

	/// <summary>Whether the item for this handle is still scheduled.</summary>
	/// <param name="handle">The handle from <see cref="Add(double, T)" />.</param>
	public bool Contains(TimelineHandle handle) => _positions.ContainsKey(handle.Sequence);

	/// <summary>Removes a scheduled item.</summary>
	/// <param name="handle">The handle from <see cref="Add(double, T)" />.</param>
	/// <returns>True if the item was scheduled and is now removed; false if it was already taken or cancelled.</returns>
	public bool Cancel(TimelineHandle handle)
	{
		if (!_positions.TryGetValue(handle.Sequence, out int index))
		{
			return false;
		}

		RemoveAt(index);

		return true;
	}

	/// <summary>
	/// Removes and returns every item due at or before the given time, ordered by time and then by the
	/// order they were added. An item due exactly at the given time is due.
	/// </summary>
	/// <param name="now">The current time. Finite.</param>
	public List<T> TakeDue(double now)
	{
		TimeChecks.RequireFinite(now, nameof(now));

		List<T> due = [];

		while (_heap.Count > 0 && _heap[0].Time <= now)
		{
			due.Add(_heap[0].Item);
			RemoveAt(0);
		}

		return due;
	}

	/// <summary>Removes every item. The add counter keeps going, so old handles never cancel new items.</summary>
	public void Clear()
	{
		_heap.Clear();
		_positions.Clear();
	}

	private static bool IsBefore(TimelineEntry<T> first, TimelineEntry<T> second) =>
		first.Time < second.Time || (first.Time == second.Time && first.Sequence < second.Sequence);

	private void Restore(TimelineEntry<T> entry, long nextSequence)
	{
		if (entry.Sequence < 0 || entry.Sequence >= nextSequence)
		{
			throw new ArgumentException(
				$"The entry number {entry.Sequence} must be at least 0 and less than {nextSequence}.",
				nameof(entry)
			);
		}

		if (_positions.ContainsKey(entry.Sequence))
		{
			throw new ArgumentException(
				$"Two entries have the number {entry.Sequence}.",
				nameof(entry)
			);
		}

		Push(entry);
	}

	private void Push(TimelineEntry<T> entry)
	{
		_heap.Add(entry);
		_positions[entry.Sequence] = _heap.Count - 1;
		SiftUp(_heap.Count - 1);
	}

	private void RemoveAt(int index)
	{
		_positions.Remove(_heap[index].Sequence);
		int lastIndex = _heap.Count - 1;
		TimelineEntry<T> last = _heap[lastIndex];
		_heap.RemoveAt(lastIndex);

		if (index == lastIndex)
		{
			return;
		}

		_heap[index] = last;
		_positions[last.Sequence] = index;
		SiftUp(index);
		SiftDown(index);
	}

	private void SiftUp(int index)
	{
		while (index > 0)
		{
			int parent = (index - 1) / 2;

			if (!IsBefore(_heap[index], _heap[parent]))
			{
				return;
			}

			Swap(index, parent);
			index = parent;
		}
	}

	private void SiftDown(int index)
	{
		while (true)
		{
			int smallest = index;
			int left = (2 * index) + 1;
			int right = left + 1;

			if (left < _heap.Count && IsBefore(_heap[left], _heap[smallest]))
			{
				smallest = left;
			}

			if (right < _heap.Count && IsBefore(_heap[right], _heap[smallest]))
			{
				smallest = right;
			}

			if (smallest == index)
			{
				return;
			}

			Swap(index, smallest);
			index = smallest;
		}
	}

	private void Swap(int first, int second)
	{
		(_heap[first], _heap[second]) = (_heap[second], _heap[first]);
		_positions[_heap[first].Sequence] = first;
		_positions[_heap[second].Sequence] = second;
	}
}
