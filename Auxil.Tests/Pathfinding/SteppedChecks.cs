using Auxil.Pathfinding;
using Auxil.Randomness;

namespace Auxil.Tests.Pathfinding;

/// <summary>Checks that a search advanced a few nodes at a time gives the one-shot answer.</summary>
public static class SteppedChecks
{
	private const int StepLimit = 1_000_000;

	public static void MatchesOneShot(
		PathfinderAlgorithm algorithm,
		WorldKind kind,
		int worlds,
		int budget
	)
	{
		for (int world = 0; world < OracleScale.Worlds(worlds); world++)
		{
			ulong seed = (ulong)(world * 2713 + (int)kind * 11);
			PathWorldSpec spec = PathWorldGenerator.Generate(seed, kind);
			using Pathfinder finder = spec.BuildFinder(algorithm);
			Dice dice = new Seed(seed).At("stepped").Dice();
			for (int query = 0; query < 6; query++)
			{
				PathPoint start = PathWorldGenerator.RandomPoint(spec, dice);
				PathPoint goal = PathWorldGenerator.RandomPoint(spec, dice);
				CheckQuery(
					finder,
					start,
					goal,
					budget,
					$"{algorithm} {kind} seed={seed} {start} -> {goal}"
				);
			}
		}
	}

	private static void CheckQuery(
		Pathfinder finder,
		PathPoint start,
		PathPoint goal,
		int budget,
		string label
	)
	{
		PathResult oneShot = finder.FindPath(start, goal);
		PathSearch search = finder.BeginSearch(start, goal);
		int steps = 0;
		while (search.Step(budget) is null)
		{
			steps++;
			steps.ShouldBeLessThan(StepLimit, label);
		}

		search.IsComplete.ShouldBeTrue(label);
		PathResult stepped = search.GetResult();
		stepped.Status.ShouldBe(oneShot.Status, label);
		stepped.Cost.ShouldBe(oneShot.Cost, label);
		stepped.Points.ShouldBe(oneShot.Points, label);
		stepped.NodesExpanded.ShouldBe(oneShot.NodesExpanded, label);
	}
}
