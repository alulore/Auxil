using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>PathfinderOptions.MaxExpansions bounds the work of one query and says so when it gives up.</summary>
public sealed class PathLimitTests
{
	private static Pathfinder FinderWithLimit(PathfinderAlgorithm algorithm, int? limit)
	{
		Pathfinder finder = new(new PathMap(64, 64), algorithm);
		finder.Options.MaxExpansions = limit;
		return finder;
	}

	[Theory]
	[InlineData(PathfinderAlgorithm.Default)]
	[InlineData(PathfinderAlgorithm.BitboardAStar)]
	[InlineData(PathfinderAlgorithm.HpaStar)]
	public void ATinyLimit_StopsALongQueryWithLimitReached(PathfinderAlgorithm algorithm)
	{
		using Pathfinder finder = FinderWithLimit(algorithm, 1);

		PathResult result = finder.FindPath(new PathPoint(0, 0), new PathPoint(63, 40));

		result.Status.ShouldBe(PathStatus.LimitReached);
		result.Points.ShouldBeEmpty();
		result.Found.ShouldBeFalse();
	}

	[Theory]
	[InlineData(PathfinderAlgorithm.JumpPointSearch)]
	[InlineData(PathfinderAlgorithm.JpsPlus)]
	public void ATinyLimit_StopsAJumpPointQueryThatNeedsSeveralJumps(PathfinderAlgorithm algorithm)
	{
		PathMap map = PathMap.FromRows(Enumerable.Repeat(new string('.', 64), 64));
		map.SetBlocked(10, 0, 1, 63);
		map.SetBlocked(30, 1, 1, 63);
		using Pathfinder finder = new(map, algorithm);
		finder.Options.MaxExpansions = 1;

		PathResult result = finder.FindPath(new PathPoint(0, 0), new PathPoint(63, 0));

		result.Status.ShouldBe(PathStatus.LimitReached);
	}

	[Theory]
	[InlineData(PathfinderAlgorithm.Default)]
	[InlineData(PathfinderAlgorithm.BitboardAStar)]
	[InlineData(PathfinderAlgorithm.JumpPointSearch)]
	[InlineData(PathfinderAlgorithm.JpsPlus)]
	[InlineData(PathfinderAlgorithm.HpaStar)]
	public void AGenerousLimit_GivesTheSameRouteAsNoLimit(PathfinderAlgorithm algorithm)
	{
		using Pathfinder unlimited = FinderWithLimit(algorithm, null);
		using Pathfinder limited = FinderWithLimit(algorithm, 1_000_000);
		PathPoint start = new(0, 0);
		PathPoint goal = new(63, 40);

		PathResult result = limited.FindPath(start, goal);

		result.Status.ShouldBe(PathStatus.Found);
		result.Points.ShouldBe(unlimited.FindPath(start, goal).Points);
		result.Cost.ShouldBe(unlimited.FindPath(start, goal).Cost);
	}

	[Fact]
	public void TheDefaultSearch_NeverExpandsMoreThanTheLimit()
	{
		using Pathfinder finder = FinderWithLimit(PathfinderAlgorithm.Default, 25);

		PathResult result = finder.FindPath(new PathPoint(0, 0), new PathPoint(63, 63));

		result.NodesExpanded.ShouldBe(25);
	}

	[Fact]
	public void AnUnreachableGoal_ReportsLimitReachedWithALimitAndNoPathWithout()
	{
		PathMap map = new(64, 64);
		map.SetBlocked(32, 0, 1, 64);
		using Pathfinder finder = new(map);
		PathPoint start = new(0, 0);
		PathPoint goal = new(63, 63);
		finder.Options.MaxExpansions = 100;

		PathStatus limited = finder.FindPath(start, goal).Status;
		finder.Options.MaxExpansions = null;

		limited.ShouldBe(PathStatus.LimitReached);
		finder.FindPath(start, goal).Status.ShouldBe(PathStatus.NoPath);
	}

	[Fact]
	public void ASteppedSearch_EndsWithLimitReached()
	{
		using Pathfinder finder = FinderWithLimit(PathfinderAlgorithm.Default, 40);
		PathSearch search = finder.BeginSearch(new PathPoint(0, 0), new PathPoint(63, 63));

		PathStatus? status = search.Step(maxNodes: 1000);

		status.ShouldBe(PathStatus.LimitReached);
		search.GetResult().Status.ShouldBe(PathStatus.LimitReached);
		search.NodesExpanded.ShouldBe(40);
	}

	[Fact]
	public void ASteppedSearch_TakingSmallStepsStopsAtTheSameLimit()
	{
		using Pathfinder finder = FinderWithLimit(PathfinderAlgorithm.Default, 40);
		PathSearch search = finder.BeginSearch(new PathPoint(0, 0), new PathPoint(63, 63));
		PathStatus?[] statuses = Enumerable
			.Range(0, 60)
			.Select(_ => search.Step(maxNodes: 1))
			.ToArray();

		statuses.Last().ShouldBe(PathStatus.LimitReached);
		search.NodesExpanded.ShouldBe(40);
	}

	[Fact]
	public void ANearestTargetSearch_HonoursTheLimit()
	{
		using Pathfinder finder = FinderWithLimit(PathfinderAlgorithm.Default, 5);

		finder.TryFindPathToNearest(
			new PathPoint(0, 0),
			[new PathPoint(63, 63), new PathPoint(60, 50)],
			out PathResult result
		);

		result.Status.ShouldBe(PathStatus.LimitReached);
	}

	[Fact]
	public void ALimitThatIsNeverHit_LeavesTheStatusAlone()
	{
		using Pathfinder finder = FinderWithLimit(PathfinderAlgorithm.Default, 100_000);

		PathResult result = finder.FindPath(new PathPoint(0, 0), new PathPoint(1, 0));

		result.Status.ShouldBe(PathStatus.Found);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-5)]
	public void ALimitBelowOne_IsRejected(int limit) =>
		Should.Throw<ArgumentOutOfRangeException>(() =>
			new PathfinderOptions().MaxExpansions = limit
		);
}
