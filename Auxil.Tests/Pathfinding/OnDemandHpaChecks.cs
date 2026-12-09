using Auxil.Pathfinding;
using Auxil.Pathfinding.Engine;
using Auxil.Randomness;

namespace Auxil.Tests.Pathfinding;

/// <summary>
/// Runs the hierarchical engine with no cost-table budget, so every in-cluster cost is computed on demand,
/// and compares it with the reference search.
/// </summary>
public static class OnDemandHpaChecks
{
	public static void MatchesOracle(WorldKind kind, int worlds)
	{
		for (int world = 0; world < worlds; world++)
		{
			ulong seed = (ulong)(world * 7919 + (int)kind * 31);
			PathWorldSpec spec = PathWorldGenerator.Generate(seed, kind);
			PathMap map = spec.BuildMap();
			HpaStar engine = new(16, intraEdgeBudget: 0);
			engine.Init(((IPathWorld)map).Grid);
			Dice dice = new Seed(seed).At("on demand").Dice();
			for (int query = 0; query < 8; query++)
			{
				CheckQuery(spec, engine, dice, $"{kind} seed={seed}");
			}
		}
	}

	private static void CheckQuery(PathWorldSpec spec, HpaStar engine, Dice dice, string label)
	{
		PathPoint? start = PathWorldGenerator.RandomWalkable(spec, dice);
		PathPoint? goal = PathWorldGenerator.RandomWalkable(spec, dice);
		if (start is null || goal is null || start == goal)
		{
			return;
		}

		string query = $"{label} {start} -> {goal}";
		int optimal = PathOracle.Distance(spec, start.Value, goal.Value);
		bool found = engine.FindPath(
			spec.Index(start.Value),
			spec.Index(goal.Value),
			out int cost,
			out _
		);
		found.ShouldBe(optimal != PathOracle.Unreachable, query + " reachability");
		if (found)
		{
			cost.ShouldBe(optimal, query);
			List<int> cells = [];
			engine.CollectPath(cells);
			PathOracle
				.WalkCost(spec, cells.Select(spec.PointOf).ToList())
				.ShouldBe(cost, query + " walked cost");
		}
	}
}
