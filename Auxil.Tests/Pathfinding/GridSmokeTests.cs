using Auxil.Pathfinding.Engine;

namespace Auxil.Tests.Pathfinding;

/// <summary>Wiring check for the test project; real black-box tests arrive with the public API.</summary>
public sealed class GridSmokeTests
{
	[Fact]
	public void TryStep()
	{
		Cases.Each(
			(int direction) =>
			{
				byte[] cells = new byte[9];
				Array.Fill(cells, Grid.OPEN);
				Grid grid = new(3, 3, 1, cells);
				int center = grid.Index(1, 1, 0);

				grid.TryStep(center, 1, 1, 0, direction, out _).ShouldBeTrue();
			},
			[0, 1, 2, 3, 4, 5, 6, 7]
		);

		byte[] cells2 = new byte[9];
		Array.Fill(cells2, Grid.OPEN);
		cells2[1 * 3 + 2] = Grid.BLOCKED;
		Grid grid2 = new(3, 3, 1, cells2);
		int center2 = grid2.Index(1, 1, 0);

		grid2.TryStep(center2, 1, 1, 0, 0, out _).ShouldBeFalse();
	}
}
