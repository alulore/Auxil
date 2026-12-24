using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

public sealed class PathMapTests
{
	[Fact]
	public void Contains_ReportsTheBounds() =>
		Cases.Each(
			(int x, int y, bool expected) =>
			{
				PathMap map = new(5, 5);

				map.Contains(x, y).ShouldBe(expected);
			},
			[
				(0, 0, true),
				(4, 4, true),
				(-1, 0, false),
				(0, -1, false),
				(5, 0, false),
				(0, 5, false),
			]
		);

	[Fact]
	public void SetBlocked()
	{
		PathMap map = new(3, 3);

		map.IsBlocked(1, 1).ShouldBeFalse();
		map.SetBlocked(1, 1);
		map.IsBlocked(1, 1).ShouldBeTrue();
		map.SetBlocked(1, 1, blocked: false);
		map.IsBlocked(1, 1).ShouldBeFalse();

		PathMap map2 = new(5, 5);

		map2.SetBlocked(1, 1, width: 3, height: 2);

		map2.IsBlocked(1, 1).ShouldBeTrue();
		map2.IsBlocked(3, 2).ShouldBeTrue();
		map2.IsBlocked(0, 1).ShouldBeFalse();
		map2.IsBlocked(4, 2).ShouldBeFalse();
		map2.IsBlocked(1, 3).ShouldBeFalse();

		PathMap map3 = new(3, 3);

		Should.Throw<ArgumentOutOfRangeException>(() => map3.SetBlocked(3, 0));
		Should.Throw<ArgumentOutOfRangeException>(() => map3.SetBlocked(0, 3));
		Should.Throw<ArgumentOutOfRangeException>(() => map3.SetBlocked(2, 2, width: 2, height: 1));
	}

	[Fact]
	public void SetExtraCost_Negative_Throws()
	{
		PathMap map = new(3, 3);

		Should.Throw<ArgumentOutOfRangeException>(() => map.SetExtraCost(1, 1, -1));
		map.HasTerrainCosts.ShouldBeFalse();
		map.SetExtraCost(1, 1, 5);
		map.HasTerrainCosts.ShouldBeTrue();
		map.GetExtraCost(1, 1).ShouldBe(5);
	}

	[Fact]
	public void FromRows()
	{
		PathMap map = PathMap.FromRows(["..#..", ".....", "#...#"]);

		map.Width.ShouldBe(5);
		map.Height.ShouldBe(3);
		map.IsBlocked(2, 0).ShouldBeTrue();
		map.IsBlocked(0, 2).ShouldBeTrue();
		map.IsBlocked(4, 2).ShouldBeTrue();
		map.IsBlocked(0, 0).ShouldBeFalse();

		Should.Throw<ArgumentException>(() => PathMap.FromRows(["...", ".."]));
		Should.Throw<ArgumentException>(() => PathMap.FromRows([]));
		Should.Throw<ArgumentException>(() => PathMap.FromRows([""]));
	}

	[Fact]
	public void PointOverloads_RequireLayerZero()
	{
		PathMap map = new(3, 3);

		map.Contains(new PathPoint(1, 1)).ShouldBeTrue();
		map.Contains(new PathPoint(1, 1, 1)).ShouldBeFalse();
		Should.Throw<ArgumentOutOfRangeException>(() => map.IsBlocked(new PathPoint(1, 1, 1)));
	}
}
