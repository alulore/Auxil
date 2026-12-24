using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>
/// Every engine against the reference search, one row per engine and kind of world. The
/// hierarchical engine's entrances are every border tile and its in-cluster costs are exact, so it
/// is optimal whenever the full cost table is kept.
/// </summary>
public sealed class PathOracleEngineTests
{
	public static TheoryData<PathfinderAlgorithm, WorldKind, int> Rows =>
		new()
		{
			{ PathfinderAlgorithm.Default, WorldKind.Plain, 100 },
			{ PathfinderAlgorithm.Default, WorldKind.Terrain, 100 },
			{ PathfinderAlgorithm.Default, WorldKind.Stacked, 100 },
			{ PathfinderAlgorithm.Default, WorldKind.StackedTerrain, 100 },
			{ PathfinderAlgorithm.Default, WorldKind.Tower, 100 },
			{ PathfinderAlgorithm.Default, WorldKind.Large, 5 },
			{ PathfinderAlgorithm.Default, WorldKind.Maze, 5 },
			{ PathfinderAlgorithm.HpaStar, WorldKind.Plain, 100 },
			{ PathfinderAlgorithm.HpaStar, WorldKind.Stacked, 100 },
			{ PathfinderAlgorithm.HpaStar, WorldKind.Tower, 100 },
			{ PathfinderAlgorithm.HpaStar, WorldKind.Large, 5 },
			{ PathfinderAlgorithm.HpaStar, WorldKind.Maze, 5 },
			{ PathfinderAlgorithm.BitboardAStar, WorldKind.Plain, 100 },
			{ PathfinderAlgorithm.BitboardAStar, WorldKind.Stacked, 100 },
			{ PathfinderAlgorithm.BitboardAStar, WorldKind.Tower, 100 },
			{ PathfinderAlgorithm.BitboardAStar, WorldKind.Maze, 5 },
			{ PathfinderAlgorithm.JumpPointSearch, WorldKind.Plain, 100 },
			{ PathfinderAlgorithm.JumpPointSearch, WorldKind.Large, 5 },
			{ PathfinderAlgorithm.JumpPointSearch, WorldKind.Maze, 5 },
			{ PathfinderAlgorithm.JpsPlus, WorldKind.Plain, 100 },
			{ PathfinderAlgorithm.JpsPlus, WorldKind.Large, 5 },
			{ PathfinderAlgorithm.JpsPlus, WorldKind.Maze, 5 },
		};

	[Theory]
	[MemberData(nameof(Rows))]
	public void IsOptimal(PathfinderAlgorithm algorithm, WorldKind kind, int worlds) =>
		PathChecks.MatchesOracle(algorithm, CostGuarantee.Optimal, kind, worlds);

	[Theory]
	[InlineData(WorldKind.Plain, 100)]
	[InlineData(WorldKind.Stacked, 100)]
	[InlineData(WorldKind.Tower, 100)]
	[InlineData(WorldKind.Large, 5)]
	[InlineData(WorldKind.Maze, 5)]
	public void HpaStarWithoutAPrecomputedTable_IsOptimal(WorldKind kind, int worlds) =>
		OnDemandHpaChecks.MatchesOracle(kind, worlds);
}
