using Auxil.Pathfinding;
using Auxil.Randomness;

namespace Auxil.Tests.Pathfinding;

/// <summary>Compares flow fields with the reference search.</summary>
public static class CrowdChecks
{
	/// <summary>
	/// Every tile has its distance and next step checked. Rebuilding a whole route is the costly
	/// part, so it is checked for every tile that has no route (cheap) and for every 17th tile that has one; 17 so that maps 16, 32 or 64 wide are not only checked down the same columns.
	/// </summary>
	private const int ROUTE_STRIDE = 17;

	public static void MatchesOracle(WorldKind kind, int worlds)
	{
		for (int world = 0; world < OracleScale.Worlds(worlds); world++)
		{
			ulong seed = (ulong)(world * 4099 + (int)kind * 13);
			PathWorldSpec spec = PathWorldGenerator.Shared(seed, kind);
			Dice dice = new Seed(seed).At("crowd").Dice();
			using CrowdField field = spec.BuildCrowdField();
			for (int goalNumber = 0; goalNumber < 3; goalNumber++)
			{
				PathPoint? goal = PathWorldGenerator.RandomWalkable(spec, dice);
				if (goal is null)
				{
					break;
				}

				field.SetGoal(goal.Value);
				CheckField(spec, field, goal.Value, $"{kind} seed={seed} goal={goal}");
			}
		}
	}

	private static void CheckField(
		PathWorldSpec spec,
		CrowdField field,
		PathPoint goal,
		string label
	)
	{
		int[] distances = PathOracle.SharedDistances(spec, goal);
		for (int index = 0; index < spec.Size; index++)
		{
			PathPoint tile = spec.PointOf(index);
			field.DistanceAt(tile).ShouldBe(distances[index], $"{label} distance at {tile}");
			CheckStep(
				spec,
				field,
				tile,
				distances,
				$"{label} from {tile}",
				index % ROUTE_STRIDE == 0
			);
		}
	}

	private static void CheckStep(
		PathWorldSpec spec,
		CrowdField field,
		PathPoint tile,
		int[] distances,
		string label,
		bool checkRoute
	)
	{
		int distance = distances[spec.Index(tile)];
		bool stepped = field.TryGetNextStep(tile, out PathPoint next);
		bool needsStep = distance > 0;
		stepped.ShouldBe(needsStep, label);
		if (needsStep)
		{
			spec.IsLegalStep(tile, next).ShouldBeTrue(label + $" illegal step to {next}");
			distances[spec.Index(next)]
				.ShouldBe(
					distance - spec.StepCost(tile, next),
					label + " step does not follow the field"
				);
		}

		bool expectRoute = distance >= 0 && spec.IsWalkable(tile);
		if (!expectRoute || checkRoute)
		{
			field.TryFindPath(tile, out PathResult route).ShouldBe(expectRoute, label);
			if (expectRoute)
			{
				CheckRoute(spec, field, route, distance, label);
			}
		}
	}

	private static void CheckRoute(
		PathWorldSpec spec,
		CrowdField field,
		PathResult route,
		int distance,
		string label
	)
	{
		route.Cost.ShouldBe(distance, label);
		PathOracle.WalkCost(spec, route.Points).ShouldBe(distance, label);
		route.Points[^1].ShouldBe(field.Goal, label);
	}
}
