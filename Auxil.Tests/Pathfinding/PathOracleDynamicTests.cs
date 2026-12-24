using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>Engines documented as safe on maps edited after construction, checked across rounds of random edits.</summary>
public sealed class PathOracleDynamicTests
{
	[Theory]
	[InlineData(WorldKind.Plain, 100)]
	[InlineData(WorldKind.Terrain, 100)]
	[InlineData(WorldKind.Stacked, 100)]
	[InlineData(WorldKind.Tower, 100)]
	[InlineData(WorldKind.Large, 5)]
	public void Default_StaysOptimalWhileTheMapChanges(WorldKind kind, int worlds) =>
		DynamicChecks.StaysCorrectWhileTheMapChanges(PathfinderAlgorithm.Default, kind, worlds);

	[Theory]
	[InlineData(WorldKind.Plain, 100)]
	[InlineData(WorldKind.Large, 5)]
	[InlineData(WorldKind.Maze, 5)]
	public void JumpPointSearch_StaysOptimalWhileTheMapChanges(WorldKind kind, int worlds) =>
		DynamicChecks.StaysCorrectWhileTheMapChanges(
			PathfinderAlgorithm.JumpPointSearch,
			kind,
			worlds
		);
}
