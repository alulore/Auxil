using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>Every algorithm lists every tile of the route when smoothing is off, not just the corners.</summary>
public sealed class JumpPointRouteTests
{
	[Fact]
	public void ListsEveryTile()
	{
		Cases.Each(
			(PathfinderAlgorithm algorithm) =>
			{
				using Pathfinder finder = new(new PathMap(12, 12), algorithm);
				finder.Options.Smooth = false;

				PathResult result = finder.FindPath(new PathPoint(0, 0), new PathPoint(11, 3));

				result.Points.Count.ShouldBe(12);
				result
					.Points.Zip(result.Points.Skip(1))
					.ShouldAllBe(pair => IsOneStep(pair.First, pair.Second));
				result.Cost.ShouldBe(3 * 14 + 8 * 10);
			},
			[
				PathfinderAlgorithm.Default,
				PathfinderAlgorithm.BitboardAStar,
				PathfinderAlgorithm.JumpPointSearch,
				PathfinderAlgorithm.JpsPlus,
				PathfinderAlgorithm.HpaStar,
			]
		);

		Cases.Each(
			(PathfinderAlgorithm algorithm) =>
			{
				PathMap map = PathMap.FromRows([
					"..........",
					"..........",
					"....####..",
					"..........",
					"..........",
				]);
				using Pathfinder finder = new(map, algorithm);
				finder.Options.Smooth = false;

				PathResult result = finder.FindPath(new PathPoint(0, 4), new PathPoint(9, 0));

				result
					.Points.Zip(result.Points.Skip(1))
					.ShouldAllBe(pair => IsOneStep(pair.First, pair.Second));
				result.Points.ShouldAllBe(point => !map.IsBlocked(point));
				result.Points.Count.ShouldBe(10);
			},
			[PathfinderAlgorithm.JumpPointSearch, PathfinderAlgorithm.JpsPlus]
		);
	}

	private static bool IsOneStep(PathPoint from, PathPoint to) =>
		Math.Abs(from.X - to.X) <= 1 && Math.Abs(from.Y - to.Y) <= 1 && from != to;
}
