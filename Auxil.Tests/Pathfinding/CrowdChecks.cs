using Auxil.Pathfinding;
using Auxil.Randomness;

namespace Auxil.Tests.Pathfinding;

/// <summary>Compares flow fields with the reference search.</summary>
public static class CrowdChecks
{
	public static void MatchesOracle(WorldKind kind, int worlds)
	{
		for (int world = 0; world < OracleScale.Worlds(worlds); world++)
		{
			ulong seed = (ulong)(world * 4099 + (int)kind * 13);
			PathWorldSpec spec = PathWorldGenerator.Generate(seed, kind);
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
		int[] distances = PathOracle.Distances(spec, goal);
		for (int index = 0; index < spec.Size; index++)
		{
			PathPoint tile = spec.PointOf(index);
			field.DistanceAt(tile).ShouldBe(distances[index], $"{label} distance at {tile}");
			CheckStep(spec, field, tile, distances, $"{label} from {tile}");
		}
	}

	private static void CheckStep(
		PathWorldSpec spec,
		CrowdField field,
		PathPoint tile,
		int[] distances,
		string label
	)
	{
		int distance = distances[spec.Index(tile)];
		bool stepped = field.TryGetNextStep(tile, out PathPoint next);
		bool found = field.TryFindPath(tile, out PathResult route);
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

		found.ShouldBe(distance >= 0 && spec.IsWalkable(tile), label);
		if (found)
		{
			route.Cost.ShouldBe(distance, label);
			PathOracle.WalkCost(spec, route.Points).ShouldBe(distance, label);
			route.Points[^1].ShouldBe(field.Goal, label);
		}
	}
}
