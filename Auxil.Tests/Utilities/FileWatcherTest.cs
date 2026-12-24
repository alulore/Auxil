using Auxil.Utilities;
using JetBrains.Annotations;

namespace Auxil.Tests.Utilities;

[TestSubject(typeof(FileWatcher))]
public sealed class FileWatcherTest : IDisposable
{
	private static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(40);
	private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

	private readonly FileWatcherHarness _harness = new();

	public void Dispose()
	{
		_harness.Dispose();
		GC.SuppressFinalize(this);
	}

	[Fact]
	public void Start_ThrowsWhenDirectoryMissing()
	{
		string missing = Path.Combine(Path.GetTempPath(), $"uphoric-fw-missing-{Guid.NewGuid():N}");
		using FileWatcher watcher = new(missing);

		Should.Throw<DirectoryNotFoundException>(watcher.Start);
	}

	[Fact]
	public void StartAndStop_AreIdempotent()
	{
		_harness.Watcher.Start();
		_harness.Watcher.IsRunning.ShouldBeTrue();

		_harness.Watcher.Stop();
		_harness.Watcher.IsRunning.ShouldBeFalse();
		_harness.Watcher.Stop();
		_harness.Watcher.IsRunning.ShouldBeFalse();
	}

	[Fact]
	public void Start_AfterDispose_Throws()
	{
		_harness.Watcher.Dispose();

		Should.Throw<ObjectDisposedException>(_harness.Watcher.Start);
	}

	[Fact]
	public async Task Changes_AreDeliveredAsOneBurstOnceTheQuietPeriodEnds()
	{
		ManualClock clock = new();
		using FileWatcherHarness harness = new(
			new FileWatcherOptions { Debounce = TimeSpan.FromMilliseconds(100) },
			clock
		);

		harness.Watcher.EnqueueEvent(FileWatcherEventKind.Created, harness.PathOf("f0.txt"), null);
		await clock.NextTimerAsync();
		clock.Advance(TimeSpan.FromMilliseconds(99));
		harness.Watcher.EnqueueEvent(FileWatcherEventKind.Created, harness.PathOf("f1.txt"), null);
		await clock.NextTimerAsync();
		clock.Advance(TimeSpan.FromMilliseconds(99));
		harness.Watcher.EnqueueEvent(FileWatcherEventKind.Created, harness.PathOf("f2.txt"), null);
		await clock.NextTimerAsync();

		harness.Bursts.ShouldBeEmpty("each change starts the quiet period again");

		clock.Advance(TimeSpan.FromMilliseconds(100));
		await harness.WaitForPathsAsync("f0.txt", "f1.txt", "f2.txt");
		harness.Watcher.Stop();

		harness.Bursts.Count.ShouldBe(1);
		harness
			.Bursts[0]
			.Events.Select(e => e.RelativePath)
			.ShouldBe(["f0.txt", "f1.txt", "f2.txt"]);
	}

	[Fact]
	public async Task ChangesAfterAQuietPeriod_ArriveInTheNextBurst()
	{
		ManualClock clock = new();
		using FileWatcherHarness harness = new(
			new FileWatcherOptions { Debounce = TimeSpan.FromMilliseconds(100) },
			clock
		);

		harness.Watcher.EnqueueEvent(FileWatcherEventKind.Created, harness.PathOf("one.txt"), null);
		await clock.NextTimerAsync();
		clock.Advance(TimeSpan.FromMilliseconds(100));
		await harness.WaitForPathsAsync("one.txt");

		harness.Watcher.EnqueueEvent(FileWatcherEventKind.Created, harness.PathOf("two.txt"), null);
		await clock.NextTimerAsync();
		clock.Advance(TimeSpan.FromMilliseconds(100));
		await harness.WaitForPathsAsync("two.txt");

		harness
			.Bursts.Select(b => b.Events.Select(e => e.RelativePath).ToArray())
			.ShouldBe([
				["one.txt"],
				["two.txt"],
			]);
	}

	[Fact]
	public void Stop_DeliversPendingEventsWithTheirDetails()
	{
		using FileWatcherHarness harness = new(
			new FileWatcherOptions { Debounce = TimeSpan.FromMinutes(5) }
		);
		string nested = harness.PathOf(Path.Combine("sub", "nested.txt"));

		harness.Watcher.EnqueueEvent(FileWatcherEventKind.Created, harness.Root, null);
		harness.Watcher.EnqueueEvent(
			FileWatcherEventKind.Renamed,
			nested,
			harness.PathOf("old.txt")
		);
		harness.Watcher.Stop();

		FileWatcherEventArgs folder = harness.Events.Single(e => e.RelativePath == ".");
		folder.IsDirectory.ShouldBeTrue();
		folder.OldFullPath.ShouldBeNull();
		FileWatcherEventArgs renamed = harness.Events.Single(e =>
			e.Kind == FileWatcherEventKind.Renamed
		);
		renamed.RelativePath.ShouldBe("sub/nested.txt");
		renamed.FullPath.ShouldBe(Path.GetFullPath(nested));
		renamed.OldRelativePath.ShouldBe("old.txt");
		renamed.OldFullPath.ShouldBe(Path.GetFullPath(harness.PathOf("old.txt")));
		renamed.IsDirectory.ShouldBeFalse();
	}

	[Fact]
	public void IgnoredPaths_AreDroppedEvenWhenAFileIsRenamedIntoThem()
	{
		using FileWatcherHarness harness = new(
			new FileWatcherOptions
			{
				Debounce = TimeSpan.FromMinutes(5),
				IgnoredPaths = ["bin", "out.txt"],
			}
		);

		harness.Watcher.EnqueueEvent(
			FileWatcherEventKind.Created,
			harness.PathOf(Path.Combine("bin", "a.dll")),
			null
		);
		harness.Watcher.EnqueueEvent(
			FileWatcherEventKind.Renamed,
			harness.PathOf("out.txt"),
			harness.PathOf("a.txt")
		);
		harness.Watcher.EnqueueEvent(
			FileWatcherEventKind.Created,
			harness.PathOf("after.txt"),
			null
		);
		harness.Watcher.Stop();

		harness.Events.Select(e => e.RelativePath).ShouldBe(["after.txt"]);
	}

	[Fact]
	public async Task ThrowingBurstHandler_DoesNotStopFutureDispatch()
	{
		ManualClock clock = new();
		using FileWatcherHarness harness = new(
			new FileWatcherOptions { Debounce = Debounce },
			clock
		);
		harness.Watcher.Burst += (_, _) =>
			throw new InvalidOperationException("expected callback failure");

		await DeliverAsync(harness, clock, "first.txt");
		await DeliverAsync(harness, clock, "second.txt");

		harness.Bursts.Count.ShouldBe(2);
	}

	[Fact]
	public async Task Start_DuringTimedOutStopIsRejectedUntilDispatcherExits()
	{
		using FileWatcherHarness harness = new(
			new FileWatcherOptions { Debounce = Debounce },
			stopTimeout: TimeSpan.FromMilliseconds(50)
		);
		TaskCompletionSource callbackStarted = new(
			TaskCreationOptions.RunContinuationsAsynchronously
		);
		using ManualResetEventSlim releaseCallback = new(false);
		harness.Watcher.Burst += (_, _) =>
		{
			callbackStarted.TrySetResult();
			releaseCallback.Wait(Patience, TestContext.Current.CancellationToken);
		};

		try
		{
			harness.Watcher.EnqueueEvent(
				FileWatcherEventKind.Created,
				harness.PathOf("blocked.txt"),
				null
			);
			await callbackStarted.Task.WaitAsync(Patience, TestContext.Current.CancellationToken);

			await Task.Run(harness.Watcher.Stop, TestContext.Current.CancellationToken)
				.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
			Should.Throw<InvalidOperationException>(harness.Watcher.Start);

			releaseCallback.Set();
			await StartWhenDispatcherHasExitedAsync(harness.Watcher);
		}
		finally
		{
			releaseCallback.Set();
		}
	}

	private static async Task DeliverAsync(
		FileWatcherHarness harness,
		ManualClock clock,
		string path
	)
	{
		harness.Watcher.EnqueueEvent(FileWatcherEventKind.Created, harness.PathOf(path), null);
		await clock.NextTimerAsync();
		clock.Advance(Debounce);
		await harness.WaitForPathsAsync(path);
	}

	private static async Task StartWhenDispatcherHasExitedAsync(FileWatcher watcher)
	{
		using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(
			TestContext.Current.CancellationToken
		);
		deadline.CancelAfter(TimeSpan.FromSeconds(5));

		while (true)
		{
			try
			{
				watcher.Start();
				return;
			}
			catch (InvalidOperationException) when (!deadline.IsCancellationRequested)
			{
				await Task.Yield();
			}
		}
	}
}
