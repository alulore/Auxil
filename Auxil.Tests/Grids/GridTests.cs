using System.Text.Json;
using Auxil.Grids;
using Auxil.Pathfinding;
using Auxil.Randomness;

namespace Auxil.Tests.Grids;

/// <summary>Tests for grids: tiles, shapes, connected areas, sight, fitting, pathfinding maps and saving.</summary>
public sealed class GridTests
{
	private static readonly string[] Rows = ["......", "..#...", "......"];

	[Fact]
	public void Tiles()
	{
		Grid<char> map = Grid.FromRows(Rows);

		(map.Width, map.Height).ShouldBe((6, 3));
		map[2, 1].ShouldBe('#');
		map[1, 2].ShouldBe('.');
		map[5, 0] = 'x';
		map[new PathPoint(5, 0)].ShouldBe('x');
		map.Points.Count().ShouldBe(18);
		map.Points.Single(point => map[point] == '#').ShouldBe(new PathPoint(2, 1));
		new Grid<int>(3, 2, 7).ToState().Tiles.ShouldBe([7, 7, 7, 7, 7, 7]);
		new Grid<int>(3, 2, point => (point.Y * 10) + point.X)
			.ToState()
			.Tiles.ShouldBe([0, 1, 2, 10, 11, 12]);
		Grid.FromRows(Rows, tile => tile == '#')[2, 1].ShouldBeTrue();
	}

	[Fact]
	public void Shapes() =>
		Cases.Each(
			(string shape, IReadOnlyList<PathPoint> points, string[] expected) =>
				Draw(points).ShouldBe(expected, shape),
			[
				(
					"circle 0",
					Open().Circle(new(2, 2), 0),
					[".....", ".....", "..1..", ".....", "....."]
				),
				(
					"circle 1",
					Open().Circle(new(2, 2), 1),
					[".....", "..1..", ".234.", "..5..", "....."]
				),
				(
					"circle 1.5",
					Open().Circle(new(0, 0), 1.5),
					["12...", "34...", ".....", ".....", "....."]
				),
				(
					"circle 2",
					Open().Circle(new(4, 2), 2),
					["....1", "...23", "..456", "...78", "....9"]
				),
				(
					"next to",
					Open().Neighbours(new(1, 1)),
					[".1...", "4.2..", ".3...", ".....", "....."]
				),
				(
					"next to, corners",
					Open().Neighbours(new(0, 0), diagonals: true),
					[".1...", "23...", ".....", ".....", "....."]
				),
				(
					"line",
					Open().Line(new(0, 0), new(4, 2)),
					["1....", ".23..", "...45", ".....", "....."]
				),
				(
					"line back",
					Open().Line(new(4, 2), new(0, 0)),
					["5....", ".43..", "...21", ".....", "....."]
				),
				(
					"line up",
					Open().Line(new(1, 4), new(1, 1)),
					[".....", ".4...", ".3...", ".2...", ".1..."]
				),
				(
					"one tile",
					Open().Line(new(3, 3), new(3, 3)),
					[".....", ".....", ".....", "...1.", "....."]
				),
			]
		);

	[Fact]
	public void FloodFill()
	{
		Grid<char> rooms = Grid.FromRows("..#.", "..#.", "##.#");

		rooms.FloodFill(new(0, 0), IsFloor).Count.ShouldBe(4);
		rooms.FloodFill(new(3, 1), IsFloor).ShouldBe([new(3, 1), new(3, 0)]);
		rooms.FloodFill(new(2, 0), IsFloor).ShouldBeEmpty();
		rooms.FloodFill(new(0, 0), IsFloor, diagonals: true).Count.ShouldBe(7);
		Grid.FromRows(Rows).FloodFill(new(0, 0), IsFloor).Count.ShouldBe(17);
	}

	[Fact]
	public void CanSee()
	{
		Cases.Each(
			(string[] rows, bool expected) =>
			{
				Grid<char> map = Grid.FromRows(rows);
				PathPoint from = map.Points.First(point => map[point] is 'a');
				PathPoint to = map.Points.First(point => map[point] is 'b' or 'B');

				map.CanSee(from, to, IsWall).ShouldBe(expected);
				map.CanSee(to, from, IsWall).ShouldBe(expected);
			},
			[
				(["a...b"], true),
				(["a.#.b"], false),
				(["a...B"], true),
				(["a#", ".b"], true),
				(["a#", "#b"], false),
				(["a..", "#..", "..b"], true),
				(["a..", ".#.", "..b"], false),
				(["a.#", "#.b"], true),
			]
		);

		Grid<char> hall = Grid.FromRows("..#..", ".....", "..#..");

		hall.VisibleFrom(new(0, 0), 10, IsWall).Contains(new PathPoint(2, 0)).ShouldBeTrue();
		hall.VisibleFrom(new(0, 0), 10, IsWall).Contains(new PathPoint(3, 0)).ShouldBeFalse();
		hall.VisibleFrom(new(0, 1), 2, IsWall).Contains(new PathPoint(3, 1)).ShouldBeFalse();
	}

	[Fact]
	public void RandomMaps_AgreeWithPathfindingAndSeeTheSameBothWays() =>
		Cases.Each(
			(int seed) =>
			{
				Dice dice = Seed.From("grid").At(seed).Dice();
				Grid<bool> walls = new(8, 6, _ => dice.Chance(0.25));
				PathPoint a = new(dice.Range(0, 8), dice.Range(0, 6));
				PathPoint b = new(dice.Range(0, 8), dice.Range(0, 6));
				walls[a] = false;
				walls[b] = false;
				PathMap map = walls.ToPathMap(wall => wall);
				using Pathfinder finder = new(map);
				bool seen = walls.CanSee(a, b, wall => wall);

				walls.CanSee(b, a, wall => wall).ShouldBe(seen);
				seen.ShouldBe(SlowSight(walls, a, b));
				(seen || !PathSmoother.HasLineOfSight(map, a, b)).ShouldBeTrue();
				finder.TryFindPath(a, b, out _).ShouldBe(CanWalk(walls, map, a, b));
			},
			[.. Enumerable.Range(0, 100)]
		);

	[Fact]
	public void Fits() =>
		Cases.Each(
			(int x, int y, int width, int height, bool expected) =>
				Grid.FromRows(Rows)
					.Fits(new PathPoint(x, y), width, height, IsFloor)
					.ShouldBe(expected),
			[
				(0, 0, 2, 3, true),
				(1, 0, 2, 3, false),
				(3, 0, 3, 3, true),
				(4, 0, 3, 1, false),
				(0, 1, 1, 3, false),
				(-1, 0, 1, 1, false),
				(0, 0, 6, 1, true),
				(0, 0, int.MaxValue, 1, false),
			]
		);

	[Fact]
	public void ToPathMap()
	{
		PathMap map = Grid.FromRows("..#", "~..").ToPathMap(IsWall, tile => tile == '~' ? 50 : 0);

		map.IsBlocked(2, 0).ShouldBeTrue();
		map.IsBlocked(2, 1).ShouldBeFalse();
		map.GetExtraCost(0, 1).ShouldBe(50);
		map.GetExtraCost(1, 1).ShouldBe(0);
	}

	[Fact]
	public void Throws()
	{
		Grid<char> map = Grid.FromRows(Rows);

		Cases.Each(
			(Action call) => Should.Throw<ArgumentException>(call),
			[
				() => _ = map[6, 0],
				() => _ = map[0, -1],
				() => _ = map[new PathPoint(0, 0, 1)],
				() => map.Circle(new(9, 9), 1),
				() => map.Circle(new(0, 0), -1),
				() => map.Circle(new(0, 0), double.NaN),
				() => map.Line(new(0, 0), new(6, 0)),
				() => map.CanSee(new(0, 0), new(0, 3), IsWall),
				() => map.Neighbours(new(0, 3)),
				() => map.Fits(new(0, 0), 0, 1, IsFloor),
				() => _ = new Grid<int>(0, 1, 0),
				() => Grid.FromRows("..", "..."),
				() => Grid.FromRows(),
				() => Grid<int>.FromState(new GridState<int>(2, 2, [1, 2, 3])),
			]
		);
	}

	[Fact]
	public void State()
	{
		string json = JsonSerializer.Serialize(new Grid<int>(2, 1, point => point.X).ToState());
		Grid<int> restored = Grid<int>.FromState(
			JsonSerializer.Deserialize<GridState<int>>(json).ShouldNotBeNull()
		);

		json.ShouldBe("{\"Width\":2,\"Height\":1,\"Tiles\":[0,1]}");
		restored[1, 0].ShouldBe(1);
	}

	private static bool IsWall(char tile) => tile is '#' or 'B';

	private static bool IsFloor(char tile) => tile == '.';

	private static Grid<char> Open() => new(5, 5, '.');

	/// <summary>Draws each point as its place in the list, counted from 1.</summary>
	private static string[] Draw(IReadOnlyList<PathPoint> points)
	{
		Grid<char> picture = Open();

		for (int i = 0; i < points.Count; i++)
		{
			picture[points[i]] = (char)('1' + i);
		}

		return
		[
			.. Enumerable
				.Range(0, 5)
				.Select(y => string.Concat(Enumerable.Range(0, 5).Select(x => picture[x, y]))),
		];
	}

	/// <summary>Sight worked out tile by tile: a tile blocks when the line passes through its inside, and two that meet at a corner the line goes through block together.</summary>
	private static bool SlowSight(Grid<bool> walls, PathPoint from, PathPoint to)
	{
		PathPoint[] between =
		[
			.. walls.Points.Where(point => walls[point] && point != from && point != to),
		];

		return !between.Any(point => Side(from, to, point) == 0 && IsBetween(from, to, point))
			&& !between.Any(point =>
				between.Any(other =>
					Math.Abs(point.X - other.X) == 1
					&& Math.Abs(point.Y - other.Y) == 1
					&& IsBetween(from, to, point)
					&& IsBetween(from, to, other)
					&& Side(from, to, point, other.X - point.X, other.Y - point.Y) == 0
				)
			)
			&& !between.Any(point => CrossesInside(from, to, point));
	}

	/// <summary>Which side of the line a point is on, in units where a tile is 2 wide.</summary>
	private static int Side(
		PathPoint from,
		PathPoint to,
		PathPoint point,
		int dx = 0,
		int dy = 0
	) =>
		Math.Sign(
			((to.X - from.X) * ((2 * (point.Y - from.Y)) + dy))
				- ((to.Y - from.Y) * ((2 * (point.X - from.X)) + dx))
		);

	private static bool IsBetween(PathPoint from, PathPoint to, PathPoint point) =>
		point.X >= Math.Min(from.X, to.X)
		&& point.X <= Math.Max(from.X, to.X)
		&& point.Y >= Math.Min(from.Y, to.Y)
		&& point.Y <= Math.Max(from.Y, to.Y);

	private static int[] Corners(PathPoint from, PathPoint to, PathPoint point) =>
		[
			Side(from, to, point, -1, -1),
			Side(from, to, point, 1, -1),
			Side(from, to, point, -1, 1),
			Side(from, to, point, 1, 1),
		];

	private static bool CrossesInside(PathPoint from, PathPoint to, PathPoint point) =>
		IsBetween(from, to, point)
		&& Corners(from, to, point).Contains(1)
		&& Corners(from, to, point).Contains(-1);

	/// <summary>Walks from tile to tile where the map lets it: a diagonal step needs one free tile beside the corner.</summary>
	private static bool CanWalk(Grid<bool> walls, PathMap map, PathPoint from, PathPoint to)
	{
		HashSet<PathPoint> reached = [from];
		Queue<PathPoint> waiting = new([from]);

		while (waiting.TryDequeue(out PathPoint point))
		{
			foreach (
				PathPoint next in walls
					.Neighbours(point, diagonals: true)
					.Where(next =>
						!walls[next]
						&& (!map.IsBlocked(point.X, next.Y) || !map.IsBlocked(next.X, point.Y))
						&& reached.Add(next)
					)
			)
			{
				waiting.Enqueue(next);
			}
		}

		return reached.Contains(to);
	}
}
