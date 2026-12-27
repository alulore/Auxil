using Auxil.Pathfinding;
using Auxil.Pathfinding.Engine;

namespace Auxil.Grids;

/// <summary>
/// A rectangle of tiles that each hold something of yours: a map of terrain, a board, the slots of a bag. It finds
/// lines, circles, connected areas, what can be seen from where, and whether something fits.
/// </summary>
/// <remarks>
/// Tiles are addressed as (X, Y) from (0, 0) at the top left, with Y growing downwards, the same as
/// <see cref="PathMap" />. Methods that return points only return points inside the grid. Not thread-safe while it is
/// being changed.
/// </remarks>
/// <example>
/// <code>
/// Grid&lt;char&gt; map = Grid.FromRows("......", "..#...", "......");
///
/// bool seen = map.CanSee(new PathPoint(1, 1), new PathPoint(4, 1), tile =&gt; tile == '#');   // false
/// PathMap walls = map.ToPathMap(tile =&gt; tile == '#');                                      // for a Pathfinder
/// </code>
/// </example>
/// <typeparam name="T">What a tile holds.</typeparam>
[PublicAPI]
public sealed class Grid<T>
{
	private static readonly (int X, int Y)[] Straight = [(0, -1), (1, 0), (0, 1), (-1, 0)];

	private static readonly (int X, int Y)[] Diagonal = [(1, -1), (1, 1), (-1, 1), (-1, -1)];

	private readonly T[] _tiles;

	/// <summary>Creates a grid with the same thing on every tile.</summary>
	/// <param name="width">Number of tiles horizontally, at least 1.</param>
	/// <param name="height">Number of tiles vertically, at least 1.</param>
	/// <param name="fill">What every tile holds.</param>
	public Grid(int width, int height, T fill)
		: this(width, height)
	{
		Array.Fill(_tiles, fill);
	}

	/// <summary>Creates a grid and asks what each tile holds, row by row from the top left.</summary>
	/// <param name="width">Number of tiles horizontally, at least 1.</param>
	/// <param name="height">Number of tiles vertically, at least 1.</param>
	/// <param name="create">What the tile at a point holds.</param>
	public Grid(int width, int height, Func<PathPoint, T> create)
		: this(width, height)
	{
		ArgumentNullException.ThrowIfNull(create);

		foreach (PathPoint point in Points)
		{
			this[point] = create(point);
		}
	}

	private Grid(int width, int height)
	{
		ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
		ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);

		Width = width;
		Height = height;
		_tiles = new T[checked(width * height)];
	}

	/// <summary>Number of tiles horizontally.</summary>
	public int Width { get; }

	/// <summary>Number of tiles vertically.</summary>
	public int Height { get; }

	/// <summary>Every point, row by row from the top left.</summary>
	public IEnumerable<PathPoint> Points => Rectangle(0, 0, Width, Height);

	/// <summary>What a tile holds.</summary>
	/// <param name="x">Horizontal position.</param>
	/// <param name="y">Vertical position.</param>
	/// <exception cref="ArgumentOutOfRangeException">The tile is outside the grid.</exception>
	public T this[int x, int y]
	{
		get => this[new PathPoint(x, y)];
		set => this[new PathPoint(x, y)] = value;
	}

	/// <summary>What a tile holds.</summary>
	/// <param name="point">The tile.</param>
	/// <exception cref="ArgumentOutOfRangeException">The tile is outside the grid.</exception>
	public T this[PathPoint point]
	{
		get => _tiles[IndexOf(point)];
		set => _tiles[IndexOf(point)] = value;
	}

	/// <summary>Restores a grid from a saved state.</summary>
	/// <param name="state">The state from <see cref="ToState" />.</param>
	public static Grid<T> FromState(GridState<T> state)
	{
		ArgumentNullException.ThrowIfNull(state);

		Grid<T> grid = new(state.Width, state.Height);

		if (state.Tiles.Count != grid._tiles.Length)
		{
			throw new ArgumentException(
				$"A grid of {state.Width} by {state.Height} has {grid._tiles.Length} tiles, not {state.Tiles.Count}.",
				nameof(state)
			);
		}

		state.Tiles.ToArray().CopyTo(grid._tiles, 0);

		return grid;
	}

	/// <summary>Captures what every tile holds.</summary>
	public GridState<T> ToState() => new(Width, Height, [.. _tiles]);

	/// <summary>Whether a tile is inside the grid.</summary>
	/// <param name="x">Horizontal position.</param>
	/// <param name="y">Vertical position.</param>
	public bool Contains(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;

	/// <summary>Whether a tile is inside the grid. The grid has one layer, layer 0.</summary>
	/// <param name="point">The tile.</param>
	public bool Contains(PathPoint point) => point.Layer == 0 && Contains(point.X, point.Y);

	/// <summary>The tiles next to a tile: up, right, down and left, and then the diagonal ones if asked for.</summary>
	/// <param name="point">A tile inside the grid.</param>
	/// <param name="diagonals">Whether tiles that only touch at a corner count.</param>
	public IReadOnlyList<PathPoint> Neighbours(PathPoint point, bool diagonals = false)
	{
		IndexOf(point);

		return
		[
			.. (diagonals ? Straight.Concat(Diagonal) : Straight)
				.Select(step => new PathPoint(point.X + step.X, point.Y + step.Y))
				.Where(Contains),
		];
	}

	/// <summary>The tiles whose centre is at most <paramref name="radius" /> tiles away, such as the area of a spell. Row by row.</summary>
	/// <param name="center">A tile inside the grid.</param>
	/// <param name="radius">The radius in tiles. 0 gives only the centre, 1 a plus shape, 1.5 a square of 3 by 3. Finite and not negative.</param>
	public IReadOnlyList<PathPoint> Circle(PathPoint center, double radius)
	{
		IndexOf(center);

		if (!double.IsFinite(radius) || radius < 0.0)
		{
			throw new ArgumentOutOfRangeException(
				nameof(radius),
				radius,
				"The radius must be finite and not negative."
			);
		}

		int reach = (int)Math.Min(radius, Math.Max(Width, Height));
		int left = Math.Max(0, center.X - reach);
		int top = Math.Max(0, center.Y - reach);
		int right = Math.Min(Width - 1, center.X + reach);
		int bottom = Math.Min(Height - 1, center.Y + reach);

		return
		[
			.. Rectangle(left, top, right - left + 1, bottom - top + 1)
				.Where(point => IsWithin(center, point, radius)),
		];
	}

	/// <summary>
	/// The tiles of a straight line, both ends included. Each tile touches the one before it, at a side or a corner.
	/// The line back has the same tiles.
	/// </summary>
	/// <param name="from">Where it starts, inside the grid.</param>
	/// <param name="to">Where it ends, inside the grid.</param>
	public IReadOnlyList<PathPoint> Line(PathPoint from, PathPoint to)
	{
		bool isForward = IndexOf(from) <= IndexOf(to);
		(PathPoint start, PathPoint end) = isForward ? (from, to) : (to, from);
		int steps = Math.Max(Math.Abs(end.X - start.X), Math.Abs(end.Y - start.Y));
		PathPoint[] line = new PathPoint[steps + 1];

		for (int i = 0; i <= steps; i++)
		{
			line[isForward ? i : steps - i] = new PathPoint(
				start.X + RoundedShare(end.X - start.X, i, steps),
				start.Y + RoundedShare(end.Y - start.Y, i, steps)
			);
		}

		return line;
	}

	/// <summary>
	/// The area around a tile: every tile that can be got to from it over tiles that belong, such as a whole room.
	/// The nearest tiles come first.
	/// </summary>
	/// <param name="start">Where to start, inside the grid.</param>
	/// <param name="belongs">Whether a tile belongs to the area, from what it holds.</param>
	/// <param name="diagonals">Whether tiles that only touch at a corner are connected.</param>
	/// <returns>The tiles, <paramref name="start" /> first; empty when the start does not belong.</returns>
	public IReadOnlyList<PathPoint> FloodFill(
		PathPoint start,
		Func<T, bool> belongs,
		bool diagonals = false
	)
	{
		ArgumentNullException.ThrowIfNull(belongs);

		if (!belongs(this[start]))
		{
			return [];
		}

		HashSet<PathPoint> seen = [start];
		List<PathPoint> area = [start];

		for (int i = 0; i < area.Count; i++)
		{
			area.AddRange(
				Neighbours(area[i], diagonals).Where(next => belongs(this[next]) && seen.Add(next))
			);
		}

		return area;
	}

	/// <summary>
	/// Whether one tile can be seen from another: no tile between them blocks the straight line from centre to centre.
	/// The two ends never block, so a wall itself can be seen. A line exactly through a corner is only blocked when the
	/// tiles on both sides of the corner block. It works both ways: if A sees B, then B sees A.
	/// </summary>
	/// <param name="from">The tile that looks, inside the grid.</param>
	/// <param name="to">The tile that is looked at, inside the grid.</param>
	/// <param name="blocks">Whether a tile blocks the view, from what it holds.</param>
	public bool CanSee(PathPoint from, PathPoint to, Func<T, bool> blocks)
	{
		ArgumentNullException.ThrowIfNull(blocks);
		IndexOf(from);
		IndexOf(to);

		return PathSmoother.LineIsClear(from, to, new SightBlocks(this, to, blocks));
	}

	/// <summary>The tiles that can be seen from a tile within a radius, itself included. Row by row.</summary>
	/// <param name="from">The tile that looks, inside the grid.</param>
	/// <param name="radius">How far it sees, in tiles, as in <see cref="Circle(PathPoint, double)" />.</param>
	/// <param name="blocks">Whether a tile blocks the view, from what it holds.</param>
	public IReadOnlyList<PathPoint> VisibleFrom(
		PathPoint from,
		double radius,
		Func<T, bool> blocks
	) => [.. Circle(from, radius).Where(point => CanSee(from, point, blocks))];

	/// <summary>Whether a rectangle of tiles is inside the grid and free, such as an item of 2 by 3 slots in a bag.</summary>
	/// <param name="topLeft">The top left tile of the rectangle. It may be outside the grid, where nothing fits.</param>
	/// <param name="width">The width in tiles, at least 1.</param>
	/// <param name="height">The height in tiles, at least 1.</param>
	/// <param name="free">Whether a tile is free, from what it holds.</param>
	public bool Fits(PathPoint topLeft, int width, int height, Func<T, bool> free)
	{
		ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
		ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
		ArgumentNullException.ThrowIfNull(free);

		return Contains(topLeft)
			&& width <= Width - topLeft.X
			&& height <= Height - topLeft.Y
			&& Rectangle(topLeft.X, topLeft.Y, width, height).All(point => free(this[point]));
	}

	/// <summary>
	/// Makes a map for a <see cref="Pathfinder" /> or a <see cref="CrowdField" />. It is a copy: make it again, or
	/// change it too, when the grid changes.
	/// </summary>
	/// <param name="blocked">Whether a tile cannot be walked on, from what it holds.</param>
	/// <param name="extraCost">The extra cost of walking on a tile, as in <see cref="PathMap.SetExtraCost(int, int, int)" />, or null for none.</param>
	public PathMap ToPathMap(Func<T, bool> blocked, Func<T, int>? extraCost = null)
	{
		ArgumentNullException.ThrowIfNull(blocked);

		PathMap map = new(Width, Height);

		foreach (PathPoint point in Points)
		{
			map.SetBlocked(point.X, point.Y, blocked(this[point]));

			if (extraCost is not null)
			{
				map.SetExtraCost(point.X, point.Y, extraCost(this[point]));
			}
		}

		return map;
	}

	private static IEnumerable<PathPoint> Rectangle(int left, int top, int width, int height)
	{
		for (int y = top; y < top + height; y++)
		{
			for (int x = left; x < left + width; x++)
			{
				yield return new PathPoint(x, y);
			}
		}
	}

	private static bool IsWithin(PathPoint center, PathPoint point, double radius)
	{
		double x = point.X - center.X;
		double y = point.Y - center.Y;

		return (x * x) + (y * y) <= radius * radius;
	}

	/// <summary>The distance after some of the steps, in whole numbers so that it is exact. A half goes away from 0.</summary>
	private static int RoundedShare(int distance, int step, int steps)
	{
		if (steps == 0)
		{
			return 0;
		}

		long share = ((2L * Math.Abs((long)distance) * step) + steps) / (2L * steps);

		return Math.Sign(distance) * (int)share;
	}

	private int IndexOf(PathPoint point) =>
		Contains(point)
			? (point.Y * Width) + point.X
			: throw new ArgumentOutOfRangeException(
				nameof(point),
				point,
				$"The tile is outside the grid of {Width} by {Height}."
			);

	private readonly struct SightBlocks(Grid<T> grid, PathPoint end, Func<T, bool> blocks)
		: ITileBlocks
	{
		public bool IsBlocked(int x, int y) => (x != end.X || y != end.Y) && blocks(grid[x, y]);
	}
}
