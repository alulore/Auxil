using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>The jump point engines against the reference search.</summary>
public sealed class PathOracleJumpPointTests
{
	[Fact]
	public void JumpPointSearch_OnPlainMaps_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.JumpPointSearch,
			CostGuarantee.Optimal,
			WorldKind.Plain,
			1500
		);

	[Fact]
	public void JumpPointSearch_OnLargeMaps_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.JumpPointSearch,
			CostGuarantee.Optimal,
			WorldKind.Large,
			40
		);

	[Fact]
	public void JumpPointSearch_OnMazes_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.JumpPointSearch,
			CostGuarantee.Optimal,
			WorldKind.Maze,
			40
		);

	[Fact]
	public void JpsPlus_OnPlainMaps_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.JpsPlus,
			CostGuarantee.Optimal,
			WorldKind.Plain,
			1500
		);

	[Fact]
	public void JpsPlus_OnLargeMaps_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.JpsPlus,
			CostGuarantee.Optimal,
			WorldKind.Large,
			40
		);

	[Fact]
	public void JpsPlus_OnMazes_IsOptimal() =>
		PathChecks.MatchesOracle(
			PathfinderAlgorithm.JpsPlus,
			CostGuarantee.Optimal,
			WorldKind.Maze,
			40
		);
}
