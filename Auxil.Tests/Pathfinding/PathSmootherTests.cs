using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

public sealed class PathSmootherTests
{
	[Fact]
	public void LineOfSight_OnAnEmptyMap_IsClear()
	{
		PathMap map = new(5, 5);

		PathSmoother.HasLineOfSight(map, new PathPoint(0, 0), new PathPoint(4, 4)).ShouldBeTrue();
	}

	[Fact]
	public void LineOfSight_ThroughAWall_IsBlocked()
	{
		PathMap map = PathMap.FromRows(["..#..", "..#..", "..#..", "..#..", "..#.."]);

		PathSmoother.HasLineOfSight(map, new PathPoint(0, 2), new PathPoint(4, 2)).ShouldBeFalse();
	}

	[Fact]
	public void LineOfSight_AcrossACostedTile_IsBlocked()
	{
		PathMap map = new(3, 3);
		map.SetExtraCost(1, 1, 5);

		PathSmoother.HasLineOfSight(map, new PathPoint(0, 0), new PathPoint(2, 2)).ShouldBeFalse();
	}

	[Fact]
	public void LineOfSight_ThroughATwoBlockedCorner_IsBlocked()
	{
		PathMap map = PathMap.FromRows([".#", "#."]);

		PathSmoother.HasLineOfSight(map, new PathPoint(0, 0), new PathPoint(1, 1)).ShouldBeFalse();
	}

	[Fact]
	public void LineOfSight_ThroughAOneBlockedCorner_IsClear()
	{
		PathMap map = PathMap.FromRows([".#", ".."]);

		PathSmoother.HasLineOfSight(map, new PathPoint(0, 0), new PathPoint(1, 1)).ShouldBeTrue();
	}

	[Fact]
	public void LineOfSight_WhereTheExactLineClipsABlockedTile_IsBlocked()
	{
		PathMap map = PathMap.FromRows(["...", ".#."]);

		PathSmoother.HasLineOfSight(map, new PathPoint(0, 0), new PathPoint(2, 1)).ShouldBeFalse();
	}

	[Fact]
	public void Smooth_LeavesShortRoutesAlone()
	{
		PathMap map = new(5, 5);
		PathPoint[] path = [new(0, 0), new(4, 4)];

		PathSmoother.Smooth(map, path).Count.ShouldBe(2);
	}

	[Fact]
	public void Smooth_RemovesPointsItCanSkip()
	{
		PathMap map = new(9, 1);
		PathPoint[] path =
		[
			new(0, 0),
			new(1, 0),
			new(2, 0),
			new(3, 0),
			new(4, 0),
			new(5, 0),
			new(6, 0),
			new(7, 0),
			new(8, 0),
		];

		IReadOnlyList<PathPoint> smoothed = PathSmoother.Smooth(map, path);

		smoothed.Count.ShouldBe(2);
		smoothed[0].ShouldBe(new PathPoint(0, 0));
		smoothed[1].ShouldBe(new PathPoint(8, 0));
	}

	[Fact]
	public void LineOfSight_OutsideTheMap_IsBlocked()
	{
		PathMap map = new(5, 5);

		PathSmoother.HasLineOfSight(map, new PathPoint(0, 0), new PathPoint(9, 9)).ShouldBeFalse();
		PathSmoother.HasLineOfSight(map, new PathPoint(2, 2), new PathPoint(2, 2)).ShouldBeTrue();
	}
}
