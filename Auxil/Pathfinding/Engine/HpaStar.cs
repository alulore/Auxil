using System.Runtime.CompilerServices;

namespace Auxil.Pathfinding.Engine;

/// <summary>
/// HPA* (Botea, Müller and Schaeffer) over fixed-size square clusters per layer.
///
/// Preprocessing partitions the map into clusters and finds "entrances": walkable cells with a
/// walkable neighbor in a different cluster, including vertical ramp moves between layers.
/// Adjacent entrance pairs across a cluster border become abstract edges. Costs between two
/// entrances of the same cluster come from a cluster-bounded Dijkstra, precomputed for all pairs
/// when the table fits a memory budget and otherwise computed on demand.
///
/// A query runs A* on the abstract graph (seeded from the start and terminated at the goal
/// cluster, and also allowed to leave and re-enter it). Every border tile is an entrance and
/// every in-cluster cost is exact, so the route is as cheap as the cheapest one on the map.
/// </summary>
internal sealed class HpaStar : IPathFinder
{
	private const long DEFAULT_INTRA_EDGE_BUDGET = 24_000_000;

	private readonly int _clusterSize;
	private readonly long _intraEdgeBudget;
	private Grid _grid = Grid.Empty;
	private byte[] _cells = [];
	private int _width,
		_height,
		_layerSize,
		_layerCount,
		_nodeCount;
	private int _clusterColumns,
		_clusterRows;

	private int[] _clusterOfCell = [];

	private int[] _entranceIndexByCell = [];
	private int[] _entranceCells = [];
	private int _entranceCount;

	private int[] _crossEdgeStart = [];
	private int[] _crossEdgeTarget = [];
	private int[] _crossEdgeCost = [];

	private int[] _clusterEntranceStart = [];
	private int[] _clusterEntrances = [];

	/// <summary>False when the truncated table would not fit, so each expansion runs its own Dijkstra instead.</summary>
	private bool _usePrecomputedIntraEdges;
	private int[] _intraEdgeStart = [];
	private int[] _intraEdgeTarget = [];
	private int[] _intraEdgeCost = [];

	/// <summary>
	/// Cost from each entrance of the goal cluster to the goal, copied out of the shared local
	/// arrays because later local searches (from the start, or per expansion) overwrite them.
	/// </summary>
	private int[] _goalEntranceCost = [];

	private int[] _localCost = [];
	private int[] _localGeneration = [];
	private int[] _localClosedGeneration = [];
	private int[] _localParent = [];
	private int _localSearchGeneration;
	private DialBucketsLazy _localQueue;

	private int[] _abstractCost = [];
	private int[] _abstractCostGeneration = [];
	private int[] _abstractFScore = [];
	private int[] _abstractOpenGeneration = [];
	private int[] _abstractClosedGeneration = [];
	private int[] _abstractParent = [];
	private int _abstractSearchGeneration;
	private int _startCell,
		_startCluster,
		_goalCluster,
		_goalCell;
	private int _bestRouteCost;
	private int _bestEndEntrance;
	private bool _directSameCluster;
	private bool _hasResult;
	private long _abstractExpansions;
	private DialHeapIndexed _abstractQueue;

	private List<int> _localPathScratch = [];
	private List<int> _abstractChainScratch = [];

	/// <param name="clusterSize">Side of a square cluster in tiles.</param>
	/// <param name="intraEdgeBudget">Most entrance pairs the exact cost table may hold before it is cut down to each entrance's nearest few; tests lower it to reach that mode on small maps.</param>
	public HpaStar(int clusterSize, long intraEdgeBudget = DEFAULT_INTRA_EDGE_BUDGET)
	{
		_clusterSize = clusterSize;
		_intraEdgeBudget = intraEdgeBudget;
	}

	public int MaxExpansions { get; set; } = int.MaxValue;

	public bool LimitReached { get; private set; }

	public void Init(Grid grid)
	{
		_grid = grid;
		_cells = grid.Cells;
		_width = grid.Width;
		_height = grid.Height;
		_layerSize = grid.LayerSize;
		_layerCount = grid.Layers;
		_nodeCount = grid.Size;
		_clusterColumns = (_width + _clusterSize - 1) / _clusterSize;
		_clusterRows = (_height + _clusterSize - 1) / _clusterSize;

		BuildClusterLayout();
		FindEntrances();
		BuildClusterEntranceLists();
		BuildCrossClusterEdges();
		AllocateQueryScratch();
		PrecomputeIntraEdges();
	}

	public void Release()
	{
		_clusterOfCell = [];
		_entranceIndexByCell = [];
		_entranceCells = [];
		_crossEdgeStart = [];
		_crossEdgeTarget = [];
		_crossEdgeCost = [];
		_clusterEntranceStart = [];
		_clusterEntrances = [];
		_intraEdgeStart = [];
		_intraEdgeTarget = [];
		_intraEdgeCost = [];
		_goalEntranceCost = [];
		_localCost = [];
		_localGeneration = [];
		_localClosedGeneration = [];
		_localParent = [];
		_abstractCost = [];
		_abstractCostGeneration = [];
		_abstractFScore = [];
		_abstractOpenGeneration = [];
		_abstractClosedGeneration = [];
		_abstractParent = [];
		_localPathScratch = [];
		_abstractChainScratch = [];
	}

	private void BuildClusterLayout()
	{
		_clusterOfCell = new int[_nodeCount];
		for (int cell = 0; cell < _nodeCount; cell++)
		{
			int x = cell % _width;
			int y = (cell % _layerSize) / _width;
			int z = cell / _layerSize;
			_clusterOfCell[cell] =
				(z * _clusterRows + y / _clusterSize) * _clusterColumns + x / _clusterSize;
		}
	}

	private void FindEntrances()
	{
		_entranceIndexByCell = new int[_nodeCount];
		Array.Fill(_entranceIndexByCell, -1);

		List<int> entrances = [];
		for (int cell = 0; cell < _nodeCount; cell++)
		{
			if (_cells[cell] == Grid.BLOCKED)
			{
				continue;
			}
			if (!HasCrossClusterNeighbor(cell))
			{
				continue;
			}
			_entranceIndexByCell[cell] = entrances.Count;
			entrances.Add(cell);
		}

		_entranceCells = entrances.ToArray();
		_entranceCount = _entranceCells.Length;
	}

	private void BuildClusterEntranceLists()
	{
		int clusterCount = _clusterColumns * _clusterRows * _layerCount;
		int[] counts = new int[clusterCount];
		for (int entrance = 0; entrance < _entranceCount; entrance++)
		{
			counts[_clusterOfCell[_entranceCells[entrance]]]++;
		}

		_clusterEntranceStart = new int[clusterCount + 1];
		for (int cluster = 0; cluster < clusterCount; cluster++)
		{
			_clusterEntranceStart[cluster + 1] = _clusterEntranceStart[cluster] + counts[cluster];
		}

		_clusterEntrances = new int[_entranceCount];
		int[] cursors = new int[clusterCount];
		Array.Copy(_clusterEntranceStart, cursors, clusterCount);
		for (int entrance = 0; entrance < _entranceCount; entrance++)
		{
			int cluster = _clusterOfCell[_entranceCells[entrance]];
			_clusterEntrances[cursors[cluster]++] = entrance;
		}
	}

	private void BuildCrossClusterEdges()
	{
		int[] degrees = new int[_entranceCount];
		for (int entrance = 0; entrance < _entranceCount; entrance++)
		{
			degrees[entrance] = CountCrossClusterNeighbors(_entranceCells[entrance]);
		}

		_crossEdgeStart = new int[_entranceCount + 1];
		for (int entrance = 0; entrance < _entranceCount; entrance++)
		{
			_crossEdgeStart[entrance + 1] = _crossEdgeStart[entrance] + degrees[entrance];
		}

		int edgeCount = _crossEdgeStart[_entranceCount];
		_crossEdgeTarget = new int[edgeCount];
		_crossEdgeCost = new int[edgeCount];

		int[] cursors = new int[_entranceCount];
		Array.Copy(_crossEdgeStart, cursors, _entranceCount);
		for (int entrance = 0; entrance < _entranceCount; entrance++)
		{
			int cell = _entranceCells[entrance];
			int x = cell % _width;
			int y = (cell % _layerSize) / _width;
			int z = cell / _layerSize;
			int cluster = _clusterOfCell[cell];
			int directionCount =
				_layerCount > 1 ? Grid.DIRECTION_COUNT : Grid.IN_PLANE_DIRECTION_COUNT;

			for (int direction = 0; direction < directionCount; direction++)
			{
				if (!_grid.TryStep(cell, x, y, z, direction, out int neighborId))
				{
					continue;
				}
				if (_clusterOfCell[neighborId] == cluster)
				{
					continue;
				}
				_crossEdgeTarget[cursors[entrance]] = _entranceIndexByCell[neighborId];
				_crossEdgeCost[cursors[entrance]] = Grid.MoveCost[direction];
				cursors[entrance]++;
			}
		}
	}

	private void AllocateQueryScratch()
	{
		_localCost = new int[_nodeCount];
		_localGeneration = new int[_nodeCount];
		_localClosedGeneration = new int[_nodeCount];
		_localParent = new int[_nodeCount];
		_localSearchGeneration = 0;

		_abstractCost = new int[_entranceCount];
		_abstractCostGeneration = new int[_entranceCount];
		_abstractFScore = new int[_entranceCount];
		_abstractOpenGeneration = new int[_entranceCount];
		_abstractClosedGeneration = new int[_entranceCount];
		_abstractParent = new int[_entranceCount];
		_goalEntranceCost = new int[_entranceCount];
		_abstractSearchGeneration = 0;

		_localPathScratch = [with(1024)];
		_abstractChainScratch = [with(64)];

		_localQueue = new DialBucketsLazy(1024);
		_localQueue.Init(_grid);
		_abstractQueue = new DialHeapIndexed(Math.Max(64, _entranceCount), 1);
		_abstractQueue.Init(_grid);
	}

	/// <summary>
	/// Precomputes entrance-to-entrance costs inside every cluster when the complete table fits the
	/// memory budget; otherwise nothing is stored and each expansion runs its own cluster-bounded
	/// Dijkstra, which gives the same costs with less memory and more time per query.
	/// </summary>
	private void PrecomputeIntraEdges()
	{
		int clusterCount = _clusterColumns * _clusterRows * _layerCount;
		long pairCount = 0;
		for (int cluster = 0; cluster < clusterCount; cluster++)
		{
			long entrances = _clusterEntranceStart[cluster + 1] - _clusterEntranceStart[cluster];
			pairCount += entrances * (entrances - 1);
		}

		_usePrecomputedIntraEdges = pairCount <= _intraEdgeBudget;
		if (_usePrecomputedIntraEdges)
		{
			PrecomputeAllIntraEdges(clusterCount);
		}
	}

	/// <summary>
	/// Costs are symmetric, so one Dijkstra per entrance fills both directions of each pair.
	/// Unreachable pairs leave slots empty; those are marked with an infinite sentinel.
	/// </summary>
	private void PrecomputeAllIntraEdges(int clusterCount)
	{
		_intraEdgeStart = new int[_entranceCount + 1];
		int cursor = 0;
		for (int entrance = 0; entrance < _entranceCount; entrance++)
		{
			int cluster = _clusterOfCell[_entranceCells[entrance]];
			_intraEdgeStart[entrance] = cursor;
			cursor += _clusterEntranceStart[cluster + 1] - _clusterEntranceStart[cluster] - 1;
		}
		_intraEdgeStart[_entranceCount] = cursor;
		_intraEdgeTarget = new int[cursor];
		_intraEdgeCost = new int[cursor];

		int[] writeCursors = new int[_entranceCount];
		Array.Copy(_intraEdgeStart, writeCursors, _entranceCount);

		for (int cluster = 0; cluster < clusterCount; cluster++)
		{
			int first = _clusterEntranceStart[cluster];
			int last = _clusterEntranceStart[cluster + 1];
			if (last - first <= 1)
			{
				continue;
			}

			for (int i = first; i < last; i++)
			{
				int entrance = _clusterEntrances[i];
				RunLocalDijkstra(_entranceCells[entrance], cluster, out int generation);
				for (int j = i + 1; j < last; j++)
				{
					int other = _clusterEntrances[j];
					int cost = LocalCostAt(_entranceCells[other], generation);
					if (cost == int.MaxValue)
					{
						continue;
					}
					_intraEdgeTarget[writeCursors[entrance]] = other;
					_intraEdgeCost[writeCursors[entrance]] = cost;
					writeCursors[entrance]++;
					_intraEdgeTarget[writeCursors[other]] = entrance;
					_intraEdgeCost[writeCursors[other]] = cost;
					writeCursors[other]++;
				}
			}
		}

		for (int entrance = 0; entrance < _entranceCount; entrance++)
		{
			for (int slot = writeCursors[entrance]; slot < _intraEdgeStart[entrance + 1]; slot++)
			{
				_intraEdgeTarget[slot] = -1;
				_intraEdgeCost[slot] = int.MaxValue / 4;
			}
		}
	}

	private bool HasCrossClusterNeighbor(int cell)
	{
		int x = cell % _width;
		int y = (cell % _layerSize) / _width;
		int z = cell / _layerSize;
		int cluster = _clusterOfCell[cell];
		int directionCount = _layerCount > 1 ? Grid.DIRECTION_COUNT : Grid.IN_PLANE_DIRECTION_COUNT;
		for (int direction = 0; direction < directionCount; direction++)
		{
			if (
				_grid.TryStep(cell, x, y, z, direction, out int neighborId)
				&& _clusterOfCell[neighborId] != cluster
			)
			{
				return true;
			}
		}
		return false;
	}

	private int CountCrossClusterNeighbors(int cell)
	{
		int x = cell % _width;
		int y = (cell % _layerSize) / _width;
		int z = cell / _layerSize;
		int cluster = _clusterOfCell[cell];
		int count = 0;
		int directionCount = _layerCount > 1 ? Grid.DIRECTION_COUNT : Grid.IN_PLANE_DIRECTION_COUNT;
		for (int direction = 0; direction < directionCount; direction++)
		{
			if (
				_grid.TryStep(cell, x, y, z, direction, out int neighborId)
				&& _clusterOfCell[neighborId] != cluster
			)
			{
				count++;
			}
		}
		return count;
	}

	public bool FindPath(int start, int goal, out int cost, out int expanded)
	{
		cost = 0;
		expanded = 0;
		LimitReached = false;
		_abstractExpansions = 0;
		_startCell = start;
		_directSameCluster = false;
		_bestEndEntrance = -1;
		_hasResult = false;
		if (start == goal)
		{
			_hasResult = true;
			return true;
		}

		_startCluster = _clusterOfCell[start];
		_goalCluster = _clusterOfCell[goal];
		_goalCell = goal;
		_bestRouteCost = int.MaxValue;

		int generation = NextAbstractGeneration();
		_abstractQueue.Clear();

		RunLocalDijkstra(goal, _goalCluster, out int goalLocalGeneration);
		CacheGoalEntranceCosts(goalLocalGeneration);

		if (TrySolveInsideGoalCluster(start, goalLocalGeneration, out cost))
		{
			return true;
		}

		SeedAbstractSearch(start, generation);
		RunAbstractSearch(generation);

		expanded = (int)Math.Min(_abstractExpansions, int.MaxValue);
		if (LimitReached || _bestRouteCost == int.MaxValue)
		{
			return false;
		}
		_hasResult = true;
		cost = _bestRouteCost;
		return true;
	}

	private int NextAbstractGeneration()
	{
		int generation = ++_abstractSearchGeneration;
		if (generation == int.MaxValue)
		{
			Array.Clear(_abstractCostGeneration);
			Array.Clear(_abstractOpenGeneration);
			Array.Clear(_abstractClosedGeneration);
			generation = _abstractSearchGeneration = 1;
		}

		return generation;
	}

	/// <summary>
	/// Records the route that stays inside the goal cluster as the best so far. That route is only
	/// the cheapest when it matches the straight-line lower bound; a cheaper one may leave the
	/// cluster and come back, so otherwise the abstract search still runs and may replace it.
	/// Returns true when the in-cluster route is provably the cheapest.
	/// </summary>
	private bool TrySolveInsideGoalCluster(int start, int goalLocalGeneration, out int cost)
	{
		cost = 0;
		if (_startCluster != _goalCluster)
		{
			return false;
		}

		int directCost = LocalCostAt(start, goalLocalGeneration);
		if (directCost == int.MaxValue)
		{
			return false;
		}

		_directSameCluster = true;
		_bestRouteCost = directCost;
		cost = directCost;
		int lowerBound = Grid.Heuristic(
			start % _width,
			start % _layerSize / _width,
			start / _layerSize,
			_goalCell % _width,
			_goalCell % _layerSize / _width,
			_goalCell / _layerSize
		);
		_hasResult = directCost == lowerBound;
		return _hasResult;
	}

	private void CacheGoalEntranceCosts(int goalLocalGeneration)
	{
		for (
			int i = _clusterEntranceStart[_goalCluster];
			i < _clusterEntranceStart[_goalCluster + 1];
			i++
		)
		{
			int entrance = _clusterEntrances[i];
			_goalEntranceCost[entrance] = LocalCostAt(
				_entranceCells[entrance],
				goalLocalGeneration
			);
		}
	}

	private void SeedAbstractSearch(int start, int generation)
	{
		RunLocalDijkstra(start, _startCluster, out int startLocalGeneration);
		for (
			int i = _clusterEntranceStart[_startCluster];
			i < _clusterEntranceStart[_startCluster + 1];
			i++
		)
		{
			int entrance = _clusterEntrances[i];
			int entranceCost = LocalCostAt(_entranceCells[entrance], startLocalGeneration);
			if (entranceCost != int.MaxValue)
			{
				RelaxEntrance(entrance, entranceCost, generation, -1);
			}
		}
	}

	/// <summary>The abstract queue pops in non-decreasing order, so the search stops at the first entrance that cannot beat the best route.</summary>
	private void RunAbstractSearch(int generation)
	{
		while (_abstractQueue.Count > 0)
		{
			int entrance = _abstractQueue.Pop(out int fScore);
			if (fScore >= _bestRouteCost)
			{
				break;
			}
			if (_abstractClosedGeneration[entrance] == generation)
			{
				continue;
			}
			_abstractClosedGeneration[entrance] = generation;
			_abstractExpansions++;
			if (_abstractExpansions > MaxExpansions)
			{
				LimitReached = true;
				return;
			}

			int entranceCost = _abstractCost[entrance];
			int cell = _entranceCells[entrance];
			int cluster = _clusterOfCell[cell];

			if (cluster == _goalCluster)
			{
				UpdateBestRoute(entrance, entranceCost, _goalEntranceCost[entrance]);
			}

			for (int slot = _crossEdgeStart[entrance]; slot < _crossEdgeStart[entrance + 1]; slot++)
			{
				RelaxEntrance(
					_crossEdgeTarget[slot],
					entranceCost + _crossEdgeCost[slot],
					generation,
					entrance
				);
			}

			if (_usePrecomputedIntraEdges)
			{
				RelaxPrecomputedIntraEdges(entrance, entranceCost, generation);
			}
			else
			{
				RelaxLazyIntraEdges(entrance, entranceCost, generation);
			}
		}
	}

	private void UpdateBestRoute(int entrance, int entranceCost, int costToGoal)
	{
		if (costToGoal == int.MaxValue)
		{
			return;
		}

		int candidate = entranceCost + costToGoal;
		if (candidate < _bestRouteCost)
		{
			_bestRouteCost = candidate;
			_directSameCluster = false;
			_bestEndEntrance = entrance;
		}
	}

	private void RelaxPrecomputedIntraEdges(int entrance, int entranceCost, int generation)
	{
		for (int slot = _intraEdgeStart[entrance]; slot < _intraEdgeStart[entrance + 1]; slot++)
		{
			int edgeCost = _intraEdgeCost[slot];
			if (edgeCost >= int.MaxValue / 4)
			{
				continue;
			}
			RelaxEntrance(_intraEdgeTarget[slot], entranceCost + edgeCost, generation, entrance);
		}
	}

	private void RelaxLazyIntraEdges(int entrance, int entranceCost, int generation)
	{
		int cell = _entranceCells[entrance];
		int cluster = _clusterOfCell[cell];
		RunLocalDijkstra(cell, cluster, out int localGeneration);
		for (int i = _clusterEntranceStart[cluster]; i < _clusterEntranceStart[cluster + 1]; i++)
		{
			int other = _clusterEntrances[i];
			if (other == entrance)
			{
				continue;
			}
			int stepCost = LocalCostAt(_entranceCells[other], localGeneration);
			if (stepCost == int.MaxValue)
			{
				continue;
			}
			RelaxEntrance(other, entranceCost + stepCost, generation, entrance);
		}
	}

	/// <summary>
	/// Reconstructs the route of the last successful <see cref="FindPath"/> into
	/// <paramref name="path"/> as cell ids from start to goal. The route is rebuilt from the
	/// abstract chain plus cluster-bounded walks, so calling this repeats a few small local
	/// searches.
	/// </summary>
	internal void CollectPath(List<int> path)
	{
		path.Clear();
		if (!_hasResult)
		{
			return;
		}

		if (_startCell == _goalCell)
		{
			path.Add(_startCell);
			return;
		}

		if (_directSameCluster)
		{
			RunLocalDijkstra(_startCell, _startCluster, out _);
			path.Add(_startCell);
			AppendLocalPath(path, _startCell, _goalCell);
			return;
		}

		if (_bestEndEntrance < 0 || _bestRouteCost == int.MaxValue)
		{
			return;
		}

		_abstractChainScratch.Clear();
		for (int entrance = _bestEndEntrance; entrance != -1; entrance = _abstractParent[entrance])
		{
			_abstractChainScratch.Add(entrance);
		}

		_abstractChainScratch.Reverse();

		path.Add(_startCell);
		RunLocalDijkstra(_startCell, _startCluster, out _);
		AppendLocalPath(path, _startCell, _entranceCells[_abstractChainScratch[0]]);

		for (int i = 0; i + 1 < _abstractChainScratch.Count; i++)
		{
			int from = _entranceCells[_abstractChainScratch[i]];
			int to = _entranceCells[_abstractChainScratch[i + 1]];
			if (_clusterOfCell[from] == _clusterOfCell[to])
			{
				RunLocalDijkstra(from, _clusterOfCell[from], out _);
				AppendLocalPath(path, from, to);
			}
			else
			{
				path.Add(to);
			}
		}

		RunLocalDijkstra(_goalCell, _goalCluster, out _);
		AppendGoalRootedPath(path, _entranceCells[_abstractChainScratch[^1]]);
	}

	/// <summary>Appends the local path from <paramref name="from"/> to <paramref name="to"/> (both included).</summary>
	private void AppendLocalPath(List<int> path, int from, int to)
	{
		_localPathScratch.Clear();
		for (int cell = to; cell != -1; cell = _localParent[cell])
		{
			_localPathScratch.Add(cell);
			if (cell == from)
			{
				break;
			}
		}

		for (int i = _localPathScratch.Count - 2; i >= 0; i--)
		{
			path.Add(_localPathScratch[i]);
		}
	}

	/// <summary>Appends the tail of a goal-rooted local search: everything after <paramref name="from"/>, up to the goal.</summary>
	private void AppendGoalRootedPath(List<int> path, int from)
	{
		for (int cell = _localParent[from]; cell != -1; cell = _localParent[cell])
		{
			path.Add(cell);
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private int LocalCostAt(int cell, int generation) =>
		_localGeneration[cell] == generation ? _localCost[cell] : int.MaxValue;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private void RelaxEntrance(int entrance, int cost, int generation, int parent)
	{
		if (_abstractClosedGeneration[entrance] == generation)
		{
			return;
		}
		if (_abstractCostGeneration[entrance] == generation && cost >= _abstractCost[entrance])
		{
			return;
		}

		_abstractCost[entrance] = cost;
		_abstractCostGeneration[entrance] = generation;
		_abstractParent[entrance] = parent;

		int cell = _entranceCells[entrance];
		int fScore =
			cost
			+ Grid.Heuristic(
				cell % _width,
				(cell % _layerSize) / _width,
				cell / _layerSize,
				_goalCell % _width,
				(_goalCell % _layerSize) / _width,
				_goalCell / _layerSize
			);
		if (_abstractOpenGeneration[entrance] != generation)
		{
			_abstractOpenGeneration[entrance] = generation;
			_abstractFScore[entrance] = fScore;
			_abstractQueue.Insert(entrance, fScore);
		}
		else if (fScore < _abstractFScore[entrance])
		{
			_abstractFScore[entrance] = fScore;
			_abstractQueue.Decrease(entrance, fScore);
		}
	}

	/// <summary>
	/// Cluster-bounded Dijkstra from <paramref name="source"/>. Fills the local cost arrays for
	/// the cluster and returns the generation they were stamped with. Never leaves the cluster.
	/// </summary>
	private void RunLocalDijkstra(int source, int cluster, out int generation)
	{
		generation = ++_localSearchGeneration;
		if (generation == int.MaxValue)
		{
			Array.Clear(_localGeneration);
			Array.Clear(_localClosedGeneration);
			generation = _localSearchGeneration = 1;
		}

		_localCost[source] = 0;
		_localGeneration[source] = generation;
		_localParent[source] = -1;
		_localQueue.Clear();
		_localQueue.Push(0, source);

		int[] localCost = _localCost;
		int[] localGeneration = _localGeneration;
		int[] localClosed = _localClosedGeneration;

		while (_localQueue.Count > 0)
		{
			int current = _localQueue.Pop(out _);
			if (localClosed[current] == generation)
			{
				continue;
			}
			localClosed[current] = generation;
			int currentCost = localCost[current];

			int x = current % _width;
			int y = (current % _layerSize) / _width;
			int z = current / _layerSize;
			int directionCount =
				_layerCount > 1 ? Grid.DIRECTION_COUNT : Grid.IN_PLANE_DIRECTION_COUNT;

			for (int direction = 0; direction < directionCount; direction++)
			{
				if (!_grid.TryStep(current, x, y, z, direction, out int neighborId))
				{
					continue;
				}
				if (_clusterOfCell[neighborId] != cluster)
				{
					continue;
				}
				int newCost = currentCost + Grid.MoveCost[direction];
				if (localGeneration[neighborId] != generation || newCost < localCost[neighborId])
				{
					localCost[neighborId] = newCost;
					localGeneration[neighborId] = generation;
					_localParent[neighborId] = current;
					_localQueue.Push(newCost, neighborId);
				}
			}
		}
	}
}
