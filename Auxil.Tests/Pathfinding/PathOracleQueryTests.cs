using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>Nearest-target queries, flow fields and stepped searches against the reference search.</summary>
public sealed class PathOracleQueryTests
{
	[Fact]
	public void NearestTarget_PicksTheCheapestGoal() =>
		Cases.Each(
			(WorldKind kind) => NearestChecks.MatchesOracle(kind, 100),
			[
				WorldKind.Plain,
				WorldKind.Terrain,
				WorldKind.Stacked,
				WorldKind.StackedTerrain,
				WorldKind.Tower,
			]
		);

	[Fact]
	public void CrowdField_DistancesAndStepsMatchTheOracle() =>
		Cases.Each(
			(WorldKind kind, int worlds) => CrowdChecks.MatchesOracle(kind, worlds),
			[
				(WorldKind.Plain, 100),
				(WorldKind.Stacked, 100),
				(WorldKind.Tower, 100),
				(WorldKind.Maze, 5),
			]
		);

	[Fact]
	public void SteppedSearch()
	{
		Cases.Each(
			(WorldKind kind, int worlds, int budget) =>
				SteppedChecks.MatchesOneShot(PathfinderAlgorithm.Default, kind, worlds, budget),
			[
				(WorldKind.Plain, 100, 1),
				(WorldKind.Terrain, 100, 3),
				(WorldKind.Tower, 100, 1),
				(WorldKind.Large, 5, 17),
			]
		);

		Cases.Each(
			(PathfinderAlgorithm algorithm) =>
				SteppedChecks.MatchesOneShot(algorithm, WorldKind.Plain, 100, 2),
			[
				PathfinderAlgorithm.BitboardAStar,
				PathfinderAlgorithm.JumpPointSearch,
				PathfinderAlgorithm.JpsPlus,
				PathfinderAlgorithm.HpaStar,
			]
		);
	}

	[Fact]
	public void TheFindersSmoothingShortcut_GivesTheSameWaypointsAsTheExhaustiveSmoother() =>
		Cases.Each(
			(PathfinderAlgorithm algorithm, WorldKind kind, int worlds) =>
				SmootherChecks.FinderMatchesTheExhaustiveSmoother(algorithm, kind, worlds),
			[
				(PathfinderAlgorithm.Default, WorldKind.Plain, 100),
				(PathfinderAlgorithm.Default, WorldKind.Terrain, 100),
				(PathfinderAlgorithm.Default, WorldKind.Maze, 5),
				(PathfinderAlgorithm.JumpPointSearch, WorldKind.Large, 5),
				(PathfinderAlgorithm.HpaStar, WorldKind.Large, 5),
			]
		);

	[Fact]
	public void SmoothedRoutes_NeverClipABlockedTile() =>
		Cases.Each(
			(PathfinderAlgorithm algorithm, WorldKind kind, int worlds) =>
				SmootherChecks.SmoothedSegmentsNeverEnterABlockedTile(algorithm, kind, worlds),
			[
				(PathfinderAlgorithm.Default, WorldKind.Plain, 100),
				(PathfinderAlgorithm.Default, WorldKind.Stacked, 100),
				(PathfinderAlgorithm.JpsPlus, WorldKind.Plain, 100),
				(PathfinderAlgorithm.Default, WorldKind.Terrain, 100),
				(PathfinderAlgorithm.BitboardAStar, WorldKind.Plain, 100),
				(PathfinderAlgorithm.HpaStar, WorldKind.Plain, 100),
				(PathfinderAlgorithm.Default, WorldKind.Large, 5),
				(PathfinderAlgorithm.JpsPlus, WorldKind.Maze, 5),
			]
		);
}
