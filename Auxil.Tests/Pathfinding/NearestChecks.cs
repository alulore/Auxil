using Auxil.Pathfinding;
using Auxil.Randomness;

namespace Auxil.Tests.Pathfinding;

/// <summary>Compares nearest-target queries with the reference search.</summary>
public static class NearestChecks
{
	public static void MatchesOracle(WorldKind kind, int worlds)
	{
		for (int world = 0; world < OracleScale.Worlds(worlds); world++)
		{
			ulong seed = (ulong)(world * 6151 + (int)kind * 17);
			PathWorldSpec spec = PathWorldGenerator.Shared(seed, kind);
			using Pathfinder finder = spec.BuildFinder(PathfinderAlgorithm.Default);
			Dice dice = new Seed(seed).At("nearest").Dice();
			for (int query = 0; query < 6; query++)
			{
				PathPoint start = PathWorldGenerator.RandomPoint(spec, dice);
				List<PathPoint> goals = Enumerable
					.Range(0, dice.Range(1, 7))
					.Select(_ => PathWorldGenerator.RandomPoint(spec, dice))
					.ToList();
				CheckQuery(spec, finder, start, goals, $"{kind} seed={seed} {start}");
			}
		}
	}

	private static void CheckQuery(
		PathWorldSpec spec,
		Pathfinder finder,
		PathPoint start,
		List<PathPoint> goals,
		string label
	)
	{
		finder.Options.Smooth = false;
		finder.TryFindPathToNearest(start, goals, out PathResult result);
		finder.TryFindPathToNearest(start, goals.AsEnumerable().Reverse(), out PathResult reversed);
		result.Status.ShouldBe(ExpectedStatus(spec, start, goals), label);
		reversed.Status.ShouldBe(result.Status, label);
		reversed.Goal.ShouldBe(result.Goal, label + " goal order changed the chosen goal");
		reversed.Points.ShouldBe(result.Points, label + " goal order changed the route");
		if (result.Found)
		{
			CheckRoute(spec, start, goals, result, label);
		}
	}

	private static PathStatus ExpectedStatus(
		PathWorldSpec spec,
		PathPoint start,
		List<PathPoint> goals
	)
	{
		if (!spec.Contains(start.X, start.Y, start.Layer))
		{
			return PathStatus.Invalid;
		}

		if (!spec.IsWalkable(start))
		{
			return PathStatus.StartBlocked;
		}

		List<PathPoint> usable = goals.Where(spec.IsWalkable).ToList();
		if (usable.Count == 0)
		{
			return PathStatus.Invalid;
		}

		int[] distances = PathOracle.SharedDistances(spec, start);
		return usable.Any(goal => distances[spec.Index(goal)] != PathOracle.Unreachable)
			? PathStatus.Found
			: PathStatus.NoPath;
	}

	private static void CheckRoute(
		PathWorldSpec spec,
		PathPoint start,
		List<PathPoint> goals,
		PathResult result,
		string label
	)
	{
		int[] distances = PathOracle.SharedDistances(spec, start);
		int best = goals
			.Where(spec.IsWalkable)
			.Select(goal => distances[spec.Index(goal)])
			.Where(distance => distance != PathOracle.Unreachable)
			.Min();
		result.Cost.ShouldBe(best, label);
		goals.ShouldContain(result.Goal, label);
		distances[spec.Index(result.Goal)].ShouldBe(best, label + " chose a farther goal");
		result.Points[0].ShouldBe(start, label);
		result.Points[^1].ShouldBe(result.Goal, label);
		PathOracle.WalkCost(spec, result.Points).ShouldBe(best, label);
	}
}
