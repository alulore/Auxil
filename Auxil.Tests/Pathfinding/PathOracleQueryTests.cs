using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>Nearest-target queries, flow fields and stepped searches against the reference search.</summary>
public sealed class PathOracleQueryTests
{
	[Theory]
	[InlineData(WorldKind.Plain)]
	[InlineData(WorldKind.Terrain)]
	[InlineData(WorldKind.Stacked)]
	[InlineData(WorldKind.StackedTerrain)]
	[InlineData(WorldKind.Tower)]
	public void NearestTarget_PicksTheCheapestGoal(WorldKind kind) =>
		NearestChecks.MatchesOracle(kind, 100);

	[Theory]
	[InlineData(WorldKind.Plain, 100)]
	[InlineData(WorldKind.Stacked, 100)]
	[InlineData(WorldKind.Tower, 100)]
	[InlineData(WorldKind.Maze, 5)]
	public void CrowdField_DistancesAndStepsMatchTheOracle(WorldKind kind, int worlds) =>
		CrowdChecks.MatchesOracle(kind, worlds);

	[Theory]
	[InlineData(WorldKind.Plain, 100, 1)]
	[InlineData(WorldKind.Terrain, 100, 3)]
	[InlineData(WorldKind.Tower, 100, 1)]
	[InlineData(WorldKind.Large, 5, 17)]
	public void SteppedSearch_OnDefault_MatchesTheOneShotSearch(
		WorldKind kind,
		int worlds,
		int budget
	) => SteppedChecks.MatchesOneShot(PathfinderAlgorithm.Default, kind, worlds, budget);

	[Theory]
	[InlineData(PathfinderAlgorithm.BitboardAStar)]
	[InlineData(PathfinderAlgorithm.JumpPointSearch)]
	[InlineData(PathfinderAlgorithm.JpsPlus)]
	[InlineData(PathfinderAlgorithm.HpaStar)]
	public void SteppedSearch_OnOtherEngines_MatchesTheOneShotSearch(
		PathfinderAlgorithm algorithm
	) => SteppedChecks.MatchesOneShot(algorithm, WorldKind.Plain, 100, 2);

	[Theory]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Plain, 100)]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Terrain, 100)]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Maze, 5)]
	[InlineData(PathfinderAlgorithm.JumpPointSearch, WorldKind.Large, 5)]
	[InlineData(PathfinderAlgorithm.HpaStar, WorldKind.Large, 5)]
	public void TheFindersSmoothingShortcut_GivesTheSameWaypointsAsTheExhaustiveSmoother(
		PathfinderAlgorithm algorithm,
		WorldKind kind,
		int worlds
	) => SmootherChecks.FinderMatchesTheExhaustiveSmoother(algorithm, kind, worlds);

	[Theory]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Plain, 100)]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Stacked, 100)]
	[InlineData(PathfinderAlgorithm.JpsPlus, WorldKind.Plain, 100)]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Terrain, 100)]
	[InlineData(PathfinderAlgorithm.BitboardAStar, WorldKind.Plain, 100)]
	[InlineData(PathfinderAlgorithm.HpaStar, WorldKind.Plain, 100)]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Large, 5)]
	[InlineData(PathfinderAlgorithm.JpsPlus, WorldKind.Maze, 5)]
	public void SmoothedRoutes_NeverClipABlockedTile(
		PathfinderAlgorithm algorithm,
		WorldKind kind,
		int worlds
	) => SmootherChecks.SmoothedSegmentsNeverEnterABlockedTile(algorithm, kind, worlds);
}
