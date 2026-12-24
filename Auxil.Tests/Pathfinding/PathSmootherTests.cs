using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

public sealed class PathSmootherTests
{
	[Fact]
	public void LineOfSight()
	{
		PathMap map = new(5, 5);

		PathSmoother.HasLineOfSight(map, new PathPoint(0, 0), new PathPoint(4, 4)).ShouldBeTrue();

		PathMap map2 = PathMap.FromRows(["..#..", "..#..", "..#..", "..#..", "..#.."]);

		PathSmoother.HasLineOfSight(map2, new PathPoint(0, 2), new PathPoint(4, 2)).ShouldBeFalse();

		PathMap map3 = new(3, 3);
		map3.SetExtraCost(1, 1, 5);

		PathSmoother.HasLineOfSight(map3, new PathPoint(0, 0), new PathPoint(2, 2)).ShouldBeFalse();
	}

	[Fact]
	public void LineOfSight_ThroughATwoBlockedCorner_IsBlocked()
	{
		PathMap map = PathMap.FromRows([".#", "#."]);

		PathSmoother.HasLineOfSight(map, new PathPoint(0, 0), new PathPoint(1, 1)).ShouldBeFalse();

		PathMap map2 = PathMap.FromRows([".#", ".."]);

		PathSmoother.HasLineOfSight(map2, new PathPoint(0, 0), new PathPoint(1, 1)).ShouldBeTrue();

		PathMap map3 = PathMap.FromRows(["...", ".#."]);

		PathSmoother.HasLineOfSight(map3, new PathPoint(0, 0), new PathPoint(2, 1)).ShouldBeFalse();
	}

	[Fact]
	public void Smooth()
	{
		PathMap map = new(5, 5);
		PathPoint[] path = [new(0, 0), new(4, 4)];

		PathSmoother.Smooth(map, path).Count.ShouldBe(2);

		PathMap map2 = new(9, 1);
		PathPoint[] path2 =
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

		IReadOnlyList<PathPoint> smoothed = PathSmoother.Smooth(map2, path2);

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
