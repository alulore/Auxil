using Auxil.Pathfinding;
using Auxil.Randomness;

namespace Auxil.Tests.Pathfinding;

/// <summary>
/// Rules every optimal engine must obey whatever the world, checked without the reference search:
/// the way there costs the same as the way back on worlds without terrain costs, no detour beats
/// the direct route, and blocking a tile never makes a route cheaper.
/// </summary>
public static class PathProperties
{
	public static void Hold(
		PathWorldSpec spec,
		PathfinderAlgorithm algorithm,
		Pathfinder finder,
		ulong seed,
		string label
	)
	{
		Dice dice = new Seed(seed).At("properties").Dice();
		PathPoint? first = PathWorldGenerator.RandomWalkable(spec, dice);
		PathPoint? second = PathWorldGenerator.RandomWalkable(spec, dice);
		PathPoint? third = PathWorldGenerator.RandomWalkable(spec, dice);
		if (first is null || second is null || third is null)
		{
			return;
		}

		finder.Options.Smooth = false;
		PathResult direct = finder.FindPath(first.Value, second.Value);
		if (!spec.HasExtraCosts)
		{
			PathResult back = finder.FindPath(second.Value, first.Value);
			back.Status.ShouldBe(direct.Status, label + " there and back differ in status");
			back.Cost.ShouldBe(direct.Cost, label + " there and back cost differently");
		}

		CheckTriangle(finder, first.Value, second.Value, third.Value, direct, label);
		CheckBlocking(spec, algorithm, direct, dice, label);
	}

	private static void CheckTriangle(
		Pathfinder finder,
		PathPoint from,
		PathPoint via,
		PathPoint to,
		PathResult first,
		string label
	)
	{
		PathResult second = finder.FindPath(via, to);
		if (!first.Found || !second.Found)
		{
			return;
		}

		PathResult whole = finder.FindPath(from, to);
		whole.Found.ShouldBeTrue(label + " no route although there is one through " + via);
		whole.Cost.ShouldBeLessThanOrEqualTo(
			first.Cost + second.Cost,
			label + " a detour through " + via + " is cheaper than the direct route"
		);
	}

	private static void CheckBlocking(
		PathWorldSpec spec,
		PathfinderAlgorithm algorithm,
		PathResult route,
		Dice dice,
		string label
	)
	{
		if (!route.Found || route.Points.Count < 3)
		{
			return;
		}

		PathPoint tile = dice.Pick(route.Points.Skip(1).SkipLast(1).ToArray());
		using Pathfinder blocked = spec.WithBlocked(tile).BuildFinder(algorithm);
		blocked.Options.Smooth = false;
		PathResult detour = blocked.FindPath(route.Points[0], route.Points[^1]);
		if (detour.Found)
		{
			detour.Cost.ShouldBeGreaterThanOrEqualTo(
				route.Cost,
				label + " blocking " + tile + " made the route cheaper"
			);
		}
	}
}
