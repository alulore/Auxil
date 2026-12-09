using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>Engines documented as safe on maps edited after construction, checked across rounds of random edits.</summary>
public sealed class PathOracleDynamicTests
{
	[Theory]
	[InlineData(WorldKind.Plain, 600)]
	[InlineData(WorldKind.Terrain, 600)]
	[InlineData(WorldKind.Stacked, 600)]
	[InlineData(WorldKind.Tower, 600)]
	[InlineData(WorldKind.Large, 20)]
	public void Default_StaysOptimalWhileTheMapChanges(WorldKind kind, int worlds) =>
		DynamicChecks.StaysCorrectWhileTheMapChanges(PathfinderAlgorithm.Default, kind, worlds);

	[Theory]
	[InlineData(WorldKind.Plain, 600)]
	[InlineData(WorldKind.Large, 20)]
	[InlineData(WorldKind.Maze, 10)]
	public void JumpPointSearch_StaysOptimalWhileTheMapChanges(WorldKind kind, int worlds) =>
		DynamicChecks.StaysCorrectWhileTheMapChanges(
			PathfinderAlgorithm.JumpPointSearch,
			kind,
			worlds
		);
}
