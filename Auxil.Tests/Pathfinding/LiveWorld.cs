using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>A real map or stack with a finder on it, plus edit methods that work on either.</summary>
public sealed class LiveWorld
{
	private readonly PathMap? _map;
	private readonly PathMapStack? _stack;

	private LiveWorld(Pathfinder finder, PathMap? map, PathMapStack? stack, bool supportsTerrain)
	{
		Finder = finder;
		_map = map;
		_stack = stack;
		SupportsTerrain = supportsTerrain;
	}

	public Pathfinder Finder { get; }

	/// <summary>True when the algorithm accepts terrain costs, so edits may add some.</summary>
	public bool SupportsTerrain { get; }

	public static LiveWorld Build(PathWorldSpec spec, PathfinderAlgorithm algorithm)
	{
		bool terrain = algorithm == PathfinderAlgorithm.Default;
		if (spec.Layers == 1)
		{
			PathMap map = spec.BuildMap();
			return new LiveWorld(new Pathfinder(map, algorithm), map, null, terrain);
		}

		PathMapStack stack = spec.BuildStack();
		return new LiveWorld(new Pathfinder(stack, algorithm), null, stack, terrain);
	}

	public void SetBlocked(PathPoint tile, bool blocked)
	{
		_map?.SetBlocked(tile.X, tile.Y, blocked);
		_stack?.SetBlocked(tile, blocked);
	}

	public void SetExtraCost(PathPoint tile, int cost)
	{
		_map?.SetExtraCost(tile.X, tile.Y, cost);
		_stack?.SetExtraCost(tile, cost);
	}
}
