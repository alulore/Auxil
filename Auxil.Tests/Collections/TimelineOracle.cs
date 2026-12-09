namespace Auxil.Tests.Collections;

/// <summary>A slow but obviously right timeline, to compare the real one against.</summary>
internal sealed class TimelineOracle
{
	private readonly List<(double Time, long Sequence, int Item)> _entries = [];
	private long _nextSequence;

	public int Count => _entries.Count;

	public double? NextTime => _entries.Count == 0 ? null : _entries.Min(entry => entry.Time);

	public long Add(double time, int item)
	{
		_entries.Add((time, _nextSequence, item));

		return _nextSequence++;
	}

	public bool Cancel(long sequence) =>
		_entries.RemoveAll(entry => entry.Sequence == sequence) > 0;

	public List<int> TakeDue(double now)
	{
		List<(double Time, long Sequence, int Item)> due =
		[
			.. _entries
				.Where(entry => entry.Time <= now)
				.OrderBy(entry => entry.Time)
				.ThenBy(entry => entry.Sequence),
		];
		_entries.RemoveAll(entry => entry.Time <= now);

		return [.. due.Select(entry => entry.Item)];
	}
}
