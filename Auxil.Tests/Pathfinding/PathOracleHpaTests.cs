using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>
/// The hierarchical engine against the reference search. Its entrances are every border tile and
/// its in-cluster costs are exact, so it is optimal whenever the full cost table is kept.
/// </summary>
public sealed class PathOracleHpaTests
{
	[Fact]
	public void OnPlainMaps_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.HpaStar,
			CostGuarantee.Optimal,
			WorldKind.Plain,
			1500
		);

	[Fact]
	public void OnStackedMaps_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.HpaStar,
			CostGuarantee.Optimal,
			WorldKind.Stacked,
			1500
		);

	[Fact]
	public void OnFourLayerTowers_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.HpaStar,
			CostGuarantee.Optimal,
			WorldKind.Tower,
			1500
		);

	[Fact]
	public void OnLargeMaps_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.HpaStar,
			CostGuarantee.Optimal,
			WorldKind.Large,
			40
		);

	[Fact]
	public void OnMazes_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.HpaStar,
			CostGuarantee.Optimal,
			WorldKind.Maze,
			40
		);

	[Theory]
	[InlineData(WorldKind.Plain, 1000)]
	[InlineData(WorldKind.Stacked, 600)]
	[InlineData(WorldKind.Tower, 600)]
	[InlineData(WorldKind.Large, 20)]
	[InlineData(WorldKind.Maze, 20)]
	public void WithoutAPrecomputedTable_IsOptimal(WorldKind kind, int worlds) =>
		OnDemandHpaChecks.MatchesOracle(kind, worlds);
}
