using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>Engines documented as safe on maps edited after construction, checked across rounds of random edits.</summary>
public sealed class PathOracleDynamicTests
{
	[Fact]
	public void StaysOptimalWhileTheMapChanges()
	{
		Cases.Each(
			(WorldKind kind, int worlds) =>
				DynamicChecks.StaysCorrectWhileTheMapChanges(
					PathfinderAlgorithm.Default,
					kind,
					worlds
				),
			[
				(WorldKind.Plain, 100),
				(WorldKind.Terrain, 100),
				(WorldKind.Stacked, 100),
				(WorldKind.Tower, 100),
				(WorldKind.Large, 5),
			]
		);

		Cases.Each(
			(WorldKind kind, int worlds) =>
				DynamicChecks.StaysCorrectWhileTheMapChanges(
					PathfinderAlgorithm.JumpPointSearch,
					kind,
					worlds
				),
			[(WorldKind.Plain, 100), (WorldKind.Large, 5), (WorldKind.Maze, 5)]
		);
	}
}
