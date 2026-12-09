using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>Sizes and costs that would silently wrap, or exhaust memory, are rejected up front.</summary>
public sealed class PathMapLimitsTests
{
	[Fact]
	public void AMapWhoseTileCountOverflowsAnInt_IsRejected() =>
		Should.Throw<ArgumentOutOfRangeException>(() => new PathMap(65537, 65537));

	[Fact]
	public void ATerrainCostAboveTheLimit_IsRejected() =>
		Should.Throw<ArgumentOutOfRangeException>(() =>
			new PathMap(3, 3).SetExtraCost(1, 1, PathMap.MAX_EXTRA_COST + 1)
		);

	[Fact]
	public void ATerrainCostAtTheLimit_IsAccepted()
	{
		PathMap map = new(3, 1);
		map.SetExtraCost(1, 0, PathMap.MAX_EXTRA_COST);

		using Pathfinder finder = new(map);

		finder
			.FindPath(new PathPoint(0, 0), new PathPoint(2, 0))
			.Cost.ShouldBe(20 + PathMap.MAX_EXTRA_COST);
	}

	[Fact]
	public void AStackTerrainCostAboveTheLimit_IsRejected()
	{
		PathMapStack stack = new();
		stack.AddLayer(new PathMap(3, 3));

		Should.Throw<ArgumentOutOfRangeException>(() =>
			stack.SetExtraCost(1, 1, 0, PathMap.MAX_EXTRA_COST + 1)
		);
	}

	[Fact]
	public void ClearingEveryTerrainCost_MakesTheMapUniformAgain()
	{
		PathMap map = new(3, 3);
		map.SetExtraCost(1, 1, 5);
		map.SetExtraCost(1, 1, 0);

		map.HasTerrainCosts.ShouldBeFalse();
		Should.NotThrow(() => new Pathfinder(map, PathfinderAlgorithm.JpsPlus).Dispose());
	}

	[Fact]
	public void ClearingOneOfTwoTerrainCosts_KeepsTheMapCosted()
	{
		PathMap map = new(3, 3);
		map.SetExtraCost(1, 1, 5);
		map.SetExtraCost(0, 0, 5);
		map.SetExtraCost(1, 1, 0);

		map.HasTerrainCosts.ShouldBeTrue();
	}

	[Fact]
	public void ClearingEveryStackTerrainCost_MakesTheStackUniformAgain()
	{
		PathMapStack stack = new();
		stack.AddLayer(new PathMap(3, 3));
		stack.SetExtraCost(1, 1, 0, 5);
		stack.SetExtraCost(1, 1, 0, 0);

		stack.HasTerrainCosts.ShouldBeFalse();
	}

	[Fact]
	public void ATerrainCostCopiedIntoAStack_CountsAsCosted()
	{
		PathMap layer = new(3, 3);
		layer.SetExtraCost(2, 2, 7);
		PathMapStack stack = new();
		stack.AddLayer(layer);

		stack.HasTerrainCosts.ShouldBeTrue();
	}

	[Theory]
	[InlineData(PathfinderAlgorithm.Default)]
	[InlineData(PathfinderAlgorithm.BitboardAStar)]
	[InlineData(PathfinderAlgorithm.JumpPointSearch)]
	[InlineData(PathfinderAlgorithm.JpsPlus)]
	[InlineData(PathfinderAlgorithm.HpaStar)]
	public void AVeryLongOpenCorridor_IsCrossedAtFullCost(PathfinderAlgorithm algorithm)
	{
		using Pathfinder finder = new(new PathMap(40_000, 1), algorithm);

		PathResult result = finder.FindPath(new PathPoint(0, 0), new PathPoint(39_999, 0));

		result.Status.ShouldBe(PathStatus.Found);
		result.Cost.ShouldBe(399_990);
	}

	[Theory]
	[InlineData(PathfinderAlgorithm.Default)]
	[InlineData(PathfinderAlgorithm.BitboardAStar)]
	[InlineData(PathfinderAlgorithm.JumpPointSearch)]
	[InlineData(PathfinderAlgorithm.JpsPlus)]
	[InlineData(PathfinderAlgorithm.HpaStar)]
	public void AVeryTallOpenCorridor_IsCrossedAtFullCost(PathfinderAlgorithm algorithm)
	{
		using Pathfinder finder = new(new PathMap(1, 40_000), algorithm);

		PathResult result = finder.FindPath(new PathPoint(0, 0), new PathPoint(0, 39_999));

		result.Status.ShouldBe(PathStatus.Found);
		result.Cost.ShouldBe(399_990);
	}
}
