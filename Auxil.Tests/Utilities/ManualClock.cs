namespace Auxil.Tests.Utilities;

/// <summary>
/// A clock that only moves when a test says so. Timers fire inside <see cref="Advance"/>, and
/// <see cref="NextTimerAsync"/> tells the test when the code under test has started waiting.
/// </summary>
internal sealed class ManualClock : TimeProvider
{
	private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

	private readonly Lock _lock = new();
	private readonly List<ManualTimer> _timers = [];
	private readonly Queue<TaskCompletionSource> _waiting = new();
	private int _unclaimed;
	private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

	public override DateTimeOffset GetUtcNow()
	{
		lock (_lock)
		{
			return _now;
		}
	}

	public override ITimer CreateTimer(
		TimerCallback callback,
		object? state,
		TimeSpan dueTime,
		TimeSpan period
	)
	{
		ManualTimer timer = new(this, callback, state);
		timer.Change(dueTime, period);
		lock (_lock)
		{
			if (_waiting.Count > 0)
			{
				_waiting.Dequeue().SetResult();
			}
			else
			{
				_unclaimed++;
			}
		}

		return timer;
	}

	/// <summary>Completes when one more timer has been created since the last call.</summary>
	public Task NextTimerAsync()
	{
		lock (_lock)
		{
			if (_unclaimed > 0)
			{
				_unclaimed--;
				return Task.CompletedTask;
			}

			TaskCompletionSource created = new(TaskCreationOptions.RunContinuationsAsynchronously);
			_waiting.Enqueue(created);
			return created.Task.WaitAsync(Patience, TestContext.Current.CancellationToken);
		}
	}

	/// <summary>Moves time forward and runs the callback of every timer that comes due.</summary>
	public void Advance(TimeSpan by)
	{
		List<ManualTimer> due;
		lock (_lock)
		{
			_now += by;
			due = [.. _timers.Where(timer => timer.IsDueAt(_now))];
			foreach (ManualTimer timer in due)
			{
				timer.Disarm();
			}
		}

		foreach (ManualTimer timer in due)
		{
			timer.Fire();
		}
	}

	private void Arm(ManualTimer timer)
	{
		lock (_lock)
		{
			if (!_timers.Contains(timer))
			{
				_timers.Add(timer);
			}
		}
	}

	private void Remove(ManualTimer timer)
	{
		lock (_lock)
		{
			_timers.Remove(timer);
		}
	}

	private sealed class ManualTimer(ManualClock clock, TimerCallback callback, object? state)
		: ITimer
	{
		private DateTimeOffset? _due;

		public bool Change(TimeSpan dueTime, TimeSpan period)
		{
			lock (clock._lock)
			{
				_due = dueTime == Timeout.InfiniteTimeSpan ? null : clock._now + dueTime;
			}

			clock.Arm(this);
			return true;
		}

		public bool IsDueAt(DateTimeOffset now) => _due is { } due && due <= now;

		public void Disarm() => _due = null;

		public void Fire() => callback(state);

		public void Dispose() => clock.Remove(this);

		public ValueTask DisposeAsync()
		{
			Dispose();
			return ValueTask.CompletedTask;
		}
	}
}
