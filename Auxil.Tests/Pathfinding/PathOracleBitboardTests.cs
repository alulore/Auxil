using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>The bitboard A* engine against the reference search.</summary>
public sealed class PathOracleBitboardTests
{
	[Fact]
	public void OnPlainMaps_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.BitboardAStar,
			CostGuarantee.Optimal,
			WorldKind.Plain,
			1500
		);

	[Fact]
	public void OnStackedMaps_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.BitboardAStar,
			CostGuarantee.Optimal,
			WorldKind.Stacked,
			1500
		);

	[Fact]
	public void OnFourLayerTowers_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.BitboardAStar,
			CostGuarantee.Optimal,
			WorldKind.Tower,
			1500
		);

	[Fact]
	public void OnLargeMapsAndMazes_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.BitboardAStar,
			CostGuarantee.Optimal,
			WorldKind.Maze,
			40
		);
}
