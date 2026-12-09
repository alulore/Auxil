using Auxil.Pathfinding;
using Auxil.Randomness;

namespace Auxil.Tests.Pathfinding;

/// <summary>
/// Maps that change between queries: engines documented as safe on edited maps must still match
/// the reference search after every round of random edits, without being rebuilt.
/// </summary>
public static class DynamicChecks
{
	private const int Rounds = 6;

	public static void StaysCorrectWhileTheMapChanges(
		PathfinderAlgorithm algorithm,
		WorldKind kind,
		int worlds
	)
	{
		for (int world = 0; world < OracleScale.Worlds(worlds); world++)
		{
			ulong seed = (ulong)(world * 3203 + (int)kind * 19);
			PathWorldSpec spec = PathWorldGenerator.Generate(seed, kind);
			LiveWorld live = LiveWorld.Build(spec, algorithm);
			using Pathfinder finder = live.Finder;
			Dice dice = new Seed(seed).At("dynamic").Dice();
			for (int round = 0; round < Rounds; round++)
			{
				Edit(spec, live, dice);
				QueryCase query = new(
					spec,
					PathWorldGenerator.RandomPoint(spec, dice),
					PathWorldGenerator.RandomPoint(spec, dice),
					CostGuarantee.Optimal,
					$"{algorithm} {kind} seed={seed} round={round}"
				);
				Check(query, finder);
			}
		}
	}

	private static void Edit(PathWorldSpec spec, LiveWorld live, Dice dice)
	{
		for (int edit = dice.Range(1, 6); edit > 0; edit--)
		{
			PathPoint tile = spec.PointOf(dice.Range(0, spec.Size));
			bool blocked = dice.Chance(0.5);
			spec.Blocked[spec.Index(tile)] = blocked;
			live.SetBlocked(tile, blocked);
			if (spec.Extra[spec.Index(tile)] > 0 || (live.SupportsTerrain && dice.Chance(0.3)))
			{
				int cost = dice.Chance(0.4) ? 0 : dice.Range(1, 30);
				spec.Extra[spec.Index(tile)] = cost;
				live.SetExtraCost(tile, cost);
			}
		}
	}

	private static void Check(QueryCase query, Pathfinder finder)
	{
		finder.Options.Smooth = false;
		PathResult result = finder.FindPath(query.Start, query.Goal);
		result.Status.ShouldBe(query.Expected, query.Label);
		if (result.Found)
		{
			result.Cost.ShouldBe(query.Optimal, query.Label);
			PathOracle.WalkCost(query.Spec, result.Points).ShouldBe(result.Cost, query.Label);
		}
	}
}
