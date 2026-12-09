namespace Auxil.Tests.Collections;

/// <summary>A plainly correct timeline built on a sorted set, to compare the real one against.</summary>
internal sealed class TimelineOracle
{
	private readonly SortedSet<(double Time, long Sequence, int Item)> _entries = [];
	private readonly Dictionary<long, (double Time, long Sequence, int Item)> _bySequence = [];
	private long _nextSequence;

	public int Count => _entries.Count;

	public double? NextTime => _entries.Count == 0 ? null : _entries.Min.Time;

	public long Add(double time, int item)
	{
		(double, long, int) entry = (time, _nextSequence, item);
		_entries.Add(entry);
		_bySequence[_nextSequence] = entry;

		return _nextSequence++;
	}

	public bool Cancel(long sequence) =>
		_bySequence.Remove(sequence, out (double Time, long Sequence, int Item) entry)
		&& _entries.Remove(entry);

	public List<int> TakeDue(double now)
	{
		List<int> due = [];

		while (_entries.Count > 0 && _entries.Min.Time <= now)
		{
			(double Time, long Sequence, int Item) first = _entries.Min;
			_entries.Remove(first);
			_bySequence.Remove(first.Sequence);
			due.Add(first.Item);
		}

		return due;
	}
}
