using Auxil.Pathfinding;
using Auxil.Randomness;

namespace Auxil.Tests.Pathfinding;

/// <summary>
/// The finder skips smoothing candidates whose stretch is not already straight-line cost. That
/// shortcut must give exactly the waypoints that trying every candidate gives.
/// </summary>
public static class SmootherChecks
{
	private const double CORNER_TOLERANCE = 1e-9;

	public static void FinderMatchesTheExhaustiveSmoother(
		PathfinderAlgorithm algorithm,
		WorldKind kind,
		int worlds
	)
	{
		for (int world = 0; world < OracleScale.Worlds(worlds); world++)
		{
			ulong seed = (ulong)(world * 1217 + (int)kind * 23);
			PathWorldSpec spec = PathWorldGenerator.Generate(seed, kind);
			PathMap map = spec.BuildMap();
			using Pathfinder raw = new(map, algorithm);
			raw.Options.Smooth = false;
			using Pathfinder smoothing = new(map, algorithm);
			Dice dice = new Seed(seed).At("smoother").Dice();
			for (int query = 0; query < 8; query++)
			{
				PathPoint start = PathWorldGenerator.RandomPoint(spec, dice);
				PathPoint goal = PathWorldGenerator.RandomPoint(spec, dice);
				PathResult route = raw.FindPath(start, goal);
				if (route.Found)
				{
					smoothing
						.FindPath(start, goal)
						.Points.ShouldBe(
							PathSmoother.Smooth(map, route.Points),
							$"{algorithm} {kind} seed={seed} {start} -> {goal}"
						);
				}
			}
		}
	}

	/// <summary>
	/// Walks every smoothed segment in fine steps along the exact straight line between tile
	/// centres and fails if the walker is ever inside a blocked tile.
	/// </summary>
	public static void SmoothedSegmentsNeverEnterABlockedTile(
		PathfinderAlgorithm algorithm,
		WorldKind kind,
		int worlds
	)
	{
		for (int world = 0; world < OracleScale.Worlds(worlds); world++)
		{
			ulong seed = (ulong)(world * 2713 + (int)kind * 41);
			PathWorldSpec spec = PathWorldGenerator.Generate(seed, kind);
			using Pathfinder finder = spec.BuildFinder(algorithm);
			Dice dice = new Seed(seed).At("clip").Dice();
			for (int query = 0; query < 8; query++)
			{
				PathPoint start = PathWorldGenerator.RandomPoint(spec, dice);
				PathPoint goal = PathWorldGenerator.RandomPoint(spec, dice);
				PathResult route = finder.FindPath(start, goal);
				if (route.Found)
				{
					AssertSegmentsAreClear(
						spec,
						route.Points,
						$"{algorithm} {kind} seed={seed} {start} -> {goal}"
					);
				}
			}
		}
	}

	private static void AssertSegmentsAreClear(
		PathWorldSpec spec,
		IReadOnlyList<PathPoint> points,
		string label
	)
	{
		for (int i = 1; i < points.Count; i++)
		{
			PathPoint from = points[i - 1];
			PathPoint to = points[i];
			if (from.Layer != to.Layer)
			{
				continue;
			}

			int samples = 64 * Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y)) + 1;
			for (int sample = 0; sample <= samples; sample++)
			{
				double t = sample / (double)samples;
				double x = from.X + 0.5 + t * (to.X - from.X);
				double y = from.Y + 0.5 + t * (to.Y - from.Y);
				PathPoint tile = new((int)Math.Floor(x), (int)Math.Floor(y), from.Layer);
				(IsOnTileCorner(x, y) || spec.IsWalkable(tile)).ShouldBeTrue(
					$"{label}: {from} -> {to} enters blocked {tile}"
				);
			}
		}
	}

	private static bool IsOnTileCorner(double x, double y) =>
		Math.Abs(x - Math.Round(x)) < CORNER_TOLERANCE
		&& Math.Abs(y - Math.Round(y)) < CORNER_TOLERANCE;
}
