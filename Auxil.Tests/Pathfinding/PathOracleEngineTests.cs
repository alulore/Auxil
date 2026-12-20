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
			{ PathfinderAlgorithm.Default, WorldKind.Plain, 1500 },
			{ PathfinderAlgorithm.Default, WorldKind.Terrain, 1500 },
			{ PathfinderAlgorithm.Default, WorldKind.Stacked, 1500 },
			{ PathfinderAlgorithm.Default, WorldKind.StackedTerrain, 1500 },
			{ PathfinderAlgorithm.Default, WorldKind.Tower, 1500 },
			{ PathfinderAlgorithm.Default, WorldKind.Large, 40 },
			{ PathfinderAlgorithm.Default, WorldKind.Maze, 40 },
			{ PathfinderAlgorithm.HpaStar, WorldKind.Plain, 1500 },
			{ PathfinderAlgorithm.HpaStar, WorldKind.Stacked, 1500 },
			{ PathfinderAlgorithm.HpaStar, WorldKind.Tower, 1500 },
			{ PathfinderAlgorithm.HpaStar, WorldKind.Large, 40 },
			{ PathfinderAlgorithm.HpaStar, WorldKind.Maze, 40 },
			{ PathfinderAlgorithm.BitboardAStar, WorldKind.Plain, 1500 },
			{ PathfinderAlgorithm.BitboardAStar, WorldKind.Stacked, 1500 },
			{ PathfinderAlgorithm.BitboardAStar, WorldKind.Tower, 1500 },
			{ PathfinderAlgorithm.BitboardAStar, WorldKind.Maze, 40 },
			{ PathfinderAlgorithm.JumpPointSearch, WorldKind.Plain, 1500 },
			{ PathfinderAlgorithm.JumpPointSearch, WorldKind.Large, 40 },
			{ PathfinderAlgorithm.JumpPointSearch, WorldKind.Maze, 40 },
			{ PathfinderAlgorithm.JpsPlus, WorldKind.Plain, 1500 },
			{ PathfinderAlgorithm.JpsPlus, WorldKind.Large, 40 },
			{ PathfinderAlgorithm.JpsPlus, WorldKind.Maze, 40 },
		};

	[Theory]
	[MemberData(nameof(Rows))]
	public void IsOptimal(PathfinderAlgorithm algorithm, WorldKind kind, int worlds) =>
		PathChecks.MatchesOracle(algorithm, CostGuarantee.Optimal, kind, worlds);

	[Theory]
	[InlineData(WorldKind.Plain, 1000)]
	[InlineData(WorldKind.Stacked, 600)]
	[InlineData(WorldKind.Tower, 600)]
	[InlineData(WorldKind.Large, 20)]
	[InlineData(WorldKind.Maze, 20)]
	public void HpaStarWithoutAPrecomputedTable_IsOptimal(WorldKind kind, int worlds) =>
		OnDemandHpaChecks.MatchesOracle(kind, worlds);
}
