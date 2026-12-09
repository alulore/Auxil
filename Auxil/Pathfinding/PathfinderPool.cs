using System.Diagnostics.CodeAnalysis;

namespace Auxil.Pathfinding;

/// <summary>
/// Runs many path queries in parallel on one map or stack of maps, for servers and background
/// work. Each concurrent query gets its own <see cref="Pathfinder"/>; idle instances are reused,
/// so the expensive setup (such as JPS+ precomputation) happens at most once per concurrent query.
///
/// <code>
/// using var pool = new PathfinderPool(map);
/// PathResult route = await pool.FindPathAsync(start, goal);
/// </code>
/// </summary>
public sealed class PathfinderPool : IDisposable
{
	private readonly IPathWorld _world;
	private readonly Lock _gate = new();
	private readonly Stack<Pathfinder> _idle = [];
	private readonly List<Pathfinder> _live = [];

	[SuppressMessage(
		"Usage",
		"CA2213:Disposable fields should be disposed",
		Justification = "A waiter cancelled by Dispose finishes later on the thread pool and still locks the semaphore; disposing it first would strand that waiter. It holds no unmanaged resource (no wait handle is ever requested)."
	)]
	private readonly SemaphoreSlim _slots;
	private readonly CancellationTokenSource _lifetime = new();
	private bool _disposed;

	/// <summary>Creates a pool over a single map.</summary>
	/// <param name="map">The map every query runs on.</param>
	/// <param name="algorithm">The search engine for every query.</param>
	/// <param name="maxConcurrency">Queries allowed at once; 0 or less picks the processor count.</param>
	public PathfinderPool(
		PathMap map,
		PathfinderAlgorithm algorithm = PathfinderAlgorithm.Default,
		int maxConcurrency = 0
	)
		: this(IPathWorld.Require(map, nameof(map)), algorithm, maxConcurrency)
	{
		Map = map;
	}

	/// <summary>Creates a pool over a stack of maps.</summary>
	/// <param name="stack">The stacked maps every query runs on.</param>
	/// <param name="algorithm">The search engine for every query.</param>
	/// <param name="maxConcurrency">Queries allowed at once; 0 or less picks the processor count.</param>
	public PathfinderPool(
		PathMapStack stack,
		PathfinderAlgorithm algorithm = PathfinderAlgorithm.Default,
		int maxConcurrency = 0
	)
		: this(IPathWorld.Require(stack, nameof(stack)), algorithm, maxConcurrency)
	{
		Stack = stack;
	}

	private PathfinderPool(IPathWorld world, PathfinderAlgorithm algorithm, int maxConcurrency)
	{
		_world = world;
		Algorithm = algorithm;
		int limit = maxConcurrency > 0 ? maxConcurrency : Environment.ProcessorCount;
		_slots = new SemaphoreSlim(limit, limit);
	}

	/// <summary>The map every query runs on; null when the pool was created from a stack.</summary>
	public PathMap? Map { get; }

	/// <summary>The stack every query runs on; null when the pool was created from a single map.</summary>
	public PathMapStack? Stack { get; }

	/// <summary>The search engine every query uses.</summary>
	public PathfinderAlgorithm Algorithm { get; }

	/// <summary>Runs on the worker thread right before each search starts; lets tests hold a slot without timing.</summary>
	internal Action? BeforeSearch { get; set; }

	/// <summary>
	/// Finds a route on a pool worker. Queries beyond the concurrency limit wait for a free slot.
	/// Cancelling only stops a query that has not started yet; a running search finishes first.
	/// Disposing the pool makes queries that are still waiting for a slot throw
	/// <see cref="ObjectDisposedException"/>.
	/// </summary>
	/// <param name="start">Where the route begins.</param>
	/// <param name="goal">Where the route ends.</param>
	/// <param name="cancellationToken">Stops a query that is still waiting for a free slot.</param>
	public async Task<PathResult> FindPathAsync(
		PathPoint start,
		PathPoint goal,
		CancellationToken cancellationToken = default
	)
	{
		ThrowIfDisposed();
		await WaitForSlotAsync(cancellationToken).ConfigureAwait(false);

		Pathfinder? worker = null;
		try
		{
			worker = RentWorker();
			return await Task.Run(
					() =>
					{
						BeforeSearch?.Invoke();
						return worker.FindPath(start, goal);
					},
					cancellationToken
				)
				.ConfigureAwait(false);
		}
		finally
		{
			ReturnWorker(worker);
		}
	}

	private async Task WaitForSlotAsync(CancellationToken cancellationToken)
	{
		using CancellationTokenSource waiting = CancellationTokenSource.CreateLinkedTokenSource(
			cancellationToken,
			_lifetime.Token
		);
		try
		{
			await _slots.WaitAsync(waiting.Token).ConfigureAwait(false);
		}
		catch (OperationCanceledException exception)
			when (!cancellationToken.IsCancellationRequested)
		{
			throw new ObjectDisposedException(
				"The pool was disposed while the query waited for a free slot.",
				exception
			);
		}
	}

	private void ThrowIfDisposed()
	{
		lock (_gate)
		{
			ObjectDisposedException.ThrowIf(_disposed, this);
		}
	}

	private Pathfinder RentWorker()
	{
		lock (_gate)
		{
			ObjectDisposedException.ThrowIf(_disposed, this);
			if (_idle.TryPop(out Pathfinder? worker))
			{
				return worker;
			}

			_live.Add(CreateWorker());
			return _live[^1];
		}
	}

	/// <summary>Gives the slot back, and the worker too when one was rented (renting can fail before there is one).</summary>
	private void ReturnWorker(Pathfinder? worker)
	{
		lock (_gate)
		{
			if (_disposed)
			{
				if (worker is not null)
				{
					_live.Remove(worker);
					worker.Dispose();
				}

				return;
			}

			if (worker is not null)
			{
				_idle.Push(worker);
			}

			_slots.Release();
		}
	}

	/// <summary>Disposes the idle workers. Queries already running finish on their own; queries still waiting for a slot throw.</summary>
	public void Dispose()
	{
		lock (_gate)
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			while (_idle.TryPop(out Pathfinder? worker))
			{
				_live.Remove(worker);
				worker.Dispose();
			}
		}

		_lifetime.Cancel();
		_lifetime.Dispose();
	}

	private Pathfinder CreateWorker() =>
		_world is PathMapStack stack
			? new Pathfinder(stack, Algorithm)
			: new Pathfinder((PathMap)_world, Algorithm);
}
