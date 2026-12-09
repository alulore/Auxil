using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>Stairs keep joining exactly the two layers they were connected between.</summary>
public sealed class PathMapStackStairTests
{
	[Fact]
	public void AStairThatWasBlockedAndUnblocked_StillConnectsTheLayers()
	{
		PathMapStack stack = TwoLayersWithOneStairAtTheOrigin();
		stack.SetBlocked(new PathPoint(0, 0, 0));
		stack.SetBlocked(new PathPoint(0, 0, 0), false);

		using Pathfinder finder = new(stack);

		finder
			.TryFindPath(new PathPoint(0, 0, 0), new PathPoint(0, 0, 1), out PathResult result)
			.ShouldBeTrue();
		result.Cost.ShouldBe(10);
	}

	[Fact]
	public void UnblockingAStairTileThatIsAlreadyOpen_KeepsTheStair()
	{
		PathMapStack stack = TwoLayersWithOneStairAtTheOrigin();
		stack.SetBlocked(new PathPoint(0, 0, 1), false);

		using Pathfinder finder = new(stack);

		finder
			.TryFindPath(new PathPoint(0, 0, 0), new PathPoint(0, 0, 1), out PathResult _)
			.ShouldBeTrue();
	}

	[Fact]
	public void ABlockedStair_CannotBeUsed()
	{
		PathMapStack stack = TwoLayersWithOneStairAtTheOrigin();
		stack.SetBlocked(new PathPoint(0, 0, 1));

		using Pathfinder finder = new(stack);

		finder
			.TryFindPath(new PathPoint(0, 0, 0), new PathPoint(1, 0, 1), out PathResult result)
			.ShouldBeFalse();
		result.Status.ShouldBe(PathStatus.NoPath);
	}

	[Fact]
	public void StairsBetweenLayers0And1AndBetween2And3_DoNotJoinLayers1And2()
	{
		PathMapStack stack = StackOfLayers(4);

		stack.ConnectStairs(0, 0, lowerLayer: 0);
		stack.ConnectStairs(0, 0, lowerLayer: 2);

		using Pathfinder finder = new(stack);

		finder
			.TryFindPath(new PathPoint(0, 0, 1), new PathPoint(0, 0, 2), out PathResult result)
			.ShouldBeFalse();
		result.Status.ShouldBe(PathStatus.NoPath);
	}

	[Fact]
	public void AStairColumnThroughAMiddleLayer_JoinsAllThreeLayers()
	{
		PathMapStack stack = StackOfLayers(3);

		stack.ConnectStairs(0, 0, lowerLayer: 0);
		stack.ConnectStairs(0, 0, lowerLayer: 1);

		using Pathfinder finder = new(stack);

		finder
			.TryFindPath(new PathPoint(0, 0, 0), new PathPoint(0, 0, 2), out PathResult result)
			.ShouldBeTrue();
		result.Cost.ShouldBe(20);
	}

	private static PathMapStack StackOfLayers(int layers)
	{
		PathMapStack stack = new();
		Enumerable.Range(0, layers).ToList().ForEach(_ => stack.AddLayer(new PathMap(3, 1)));
		return stack;
	}

	private static PathMapStack TwoLayersWithOneStairAtTheOrigin()
	{
		PathMapStack stack = StackOfLayers(2);
		stack.ConnectStairs(0, 0, lowerLayer: 0);
		return stack;
	}
}
