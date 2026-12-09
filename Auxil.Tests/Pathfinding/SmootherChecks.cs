using Auxil.Pathfinding;
using Auxil.Randomness;

namespace Auxil.Tests.Pathfinding;

/// <summary>
/// The finder skips smoothing candidates whose stretch is not already straight-line cost. That
/// shortcut must give exactly the waypoints that trying every candidate gives.
/// </summary>
public static class SmootherChecks
{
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
}
