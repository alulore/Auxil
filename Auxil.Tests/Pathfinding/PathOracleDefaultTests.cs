using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>The default A* engine against the reference search: plain, terrain-cost and stacked worlds.</summary>
public sealed class PathOracleDefaultTests
{
	[Fact]
	public void OnPlainMaps_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.Default,
			CostGuarantee.Optimal,
			WorldKind.Plain,
			1500
		);

	[Fact]
	public void WithTerrainCosts_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.Default,
			CostGuarantee.Optimal,
			WorldKind.Terrain,
			1500
		);

	[Fact]
	public void OnStackedMaps_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.Default,
			CostGuarantee.Optimal,
			WorldKind.Stacked,
			1500
		);

	[Fact]
	public void OnStackedMapsWithTerrainCosts_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.Default,
			CostGuarantee.Optimal,
			WorldKind.StackedTerrain,
			1500
		);

	[Fact]
	public void OnFourLayerTowers_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.Default,
			CostGuarantee.Optimal,
			WorldKind.Tower,
			1500
		);

	[Fact]
	public void OnLargeMaps_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.Default,
			CostGuarantee.Optimal,
			WorldKind.Large,
			40
		);

	[Fact]
	public void OnMazes_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.Default,
			CostGuarantee.Optimal,
			WorldKind.Maze,
			40
		);
}
