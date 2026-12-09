using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>A stepped search whose pathfinder moved on to another query must say so, not answer for the other query.</summary>
public sealed class PathSearchStaleTests
{
	[Fact]
	public void SteppingAnAbandonedSearch_Throws()
	{
		using Pathfinder finder = new(new PathMap(30, 30));
		PathSearch abandoned = finder.BeginSearch(new PathPoint(0, 0), new PathPoint(29, 29));
		abandoned.Step(3);

		finder.FindPath(new PathPoint(29, 0), new PathPoint(0, 29));

		Should.Throw<InvalidOperationException>(() => abandoned.Step(3));
	}

	[Fact]
	public void SteppingASearchReplacedByANewSearch_Throws()
	{
		using Pathfinder finder = new(new PathMap(30, 30));
		PathSearch abandoned = finder.BeginSearch(new PathPoint(0, 0), new PathPoint(29, 29));
		finder.BeginSearch(new PathPoint(29, 0), new PathPoint(0, 29));

		Should.Throw<InvalidOperationException>(() => abandoned.Step(3));
	}

	[Fact]
	public void ReadingTheResultAfterAnotherQuery_Throws()
	{
		using Pathfinder finder = new(new PathMap(10, 10));
		PathSearch search = finder.BeginSearch(new PathPoint(0, 0), new PathPoint(9, 9));
		search.RunToCompletion(1000);

		finder.FindPath(new PathPoint(9, 0), new PathPoint(0, 9));

		Should.Throw<InvalidOperationException>(() => search.GetResult());
	}

	[Fact]
	public void ReadingTheResultAfterAnotherQuery_OnAnEngineThatRunsInOneStep_Throws()
	{
		using Pathfinder finder = new(new PathMap(10, 10), PathfinderAlgorithm.BitboardAStar);
		PathSearch search = finder.BeginSearch(new PathPoint(0, 0), new PathPoint(9, 9));
		search.Step(1);

		finder.FindPath(new PathPoint(9, 0), new PathPoint(0, 9));

		Should.Throw<InvalidOperationException>(() => search.GetResult());
	}

	[Fact]
	public void AFailedSearch_KeepsItsStatusAfterAnotherQuery()
	{
		using Pathfinder finder = new(PathMap.FromRows(["..#..", "..#.."]));
		PathSearch blocked = finder.BeginSearch(new PathPoint(0, 0), new PathPoint(4, 0));
		blocked.RunToCompletion(100);

		finder.FindPath(new PathPoint(0, 0), new PathPoint(1, 1));

		blocked.GetResult().Status.ShouldBe(PathStatus.NoPath);
	}

	[Fact]
	public void ANearestQuery_DoesNotAbandonAStepSearch()
	{
		using Pathfinder finder = new(new PathMap(10, 10));
		PathSearch search = finder.BeginSearch(new PathPoint(0, 0), new PathPoint(9, 9));
		search.Step(5);

		finder.TryFindPathToNearest(new PathPoint(9, 0), [new PathPoint(0, 9)], out PathResult _);
		search.RunToCompletion(1000);

		search.GetResult().Cost.ShouldBe(126);
	}
}
