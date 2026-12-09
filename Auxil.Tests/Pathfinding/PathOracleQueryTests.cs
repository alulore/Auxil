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
		NearestChecks.MatchesOracle(kind, 1000);

	[Theory]
	[InlineData(WorldKind.Plain, 600)]
	[InlineData(WorldKind.Stacked, 600)]
	[InlineData(WorldKind.Tower, 600)]
	[InlineData(WorldKind.Maze, 20)]
	public void CrowdField_DistancesAndStepsMatchTheOracle(WorldKind kind, int worlds) =>
		CrowdChecks.MatchesOracle(kind, worlds);

	[Theory]
	[InlineData(WorldKind.Plain, 400, 1)]
	[InlineData(WorldKind.Terrain, 400, 3)]
	[InlineData(WorldKind.Tower, 400, 1)]
	[InlineData(WorldKind.Large, 15, 17)]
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
	) => SteppedChecks.MatchesOneShot(algorithm, WorldKind.Plain, 300, 2);

	[Theory]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Plain, 800)]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Terrain, 800)]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Maze, 20)]
	[InlineData(PathfinderAlgorithm.JumpPointSearch, WorldKind.Large, 20)]
	[InlineData(PathfinderAlgorithm.HpaStar, WorldKind.Large, 20)]
	public void TheFindersSmoothingShortcut_GivesTheSameWaypointsAsTheExhaustiveSmoother(
		PathfinderAlgorithm algorithm,
		WorldKind kind,
		int worlds
	) => SmootherChecks.FinderMatchesTheExhaustiveSmoother(algorithm, kind, worlds);

	[Theory]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Plain, 800)]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Stacked, 400)]
	[InlineData(PathfinderAlgorithm.JpsPlus, WorldKind.Plain, 800)]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Terrain, 400)]
	[InlineData(PathfinderAlgorithm.BitboardAStar, WorldKind.Plain, 400)]
	[InlineData(PathfinderAlgorithm.HpaStar, WorldKind.Plain, 400)]
	[InlineData(PathfinderAlgorithm.Default, WorldKind.Large, 20)]
	[InlineData(PathfinderAlgorithm.JpsPlus, WorldKind.Maze, 20)]
	public void SmoothedRoutes_NeverClipABlockedTile(
		PathfinderAlgorithm algorithm,
		WorldKind kind,
		int worlds
	) => SmootherChecks.SmoothedSegmentsNeverEnterABlockedTile(algorithm, kind, worlds);
}
