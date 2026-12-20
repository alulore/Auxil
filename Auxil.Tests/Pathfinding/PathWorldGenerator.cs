using System.Collections.Concurrent;
using Auxil.Pathfinding;
using Auxil.Randomness;

namespace Auxil.Tests.Pathfinding;

/// <summary>Builds random worlds from a seed; the same seed always gives the same world.</summary>
public static class PathWorldGenerator
{
	private static readonly ConcurrentDictionary<
		(ulong Seed, WorldKind Kind),
		Lazy<PathWorldSpec>
	> Worlds = new();

	/// <summary>
	/// <see cref="Generate"/>, built once and shared by every test that asks for the same seed and
	/// kind. The world must not be edited.
	/// </summary>
	public static PathWorldSpec Shared(ulong seed, WorldKind kind) =>
		Worlds
			.GetOrAdd((seed, kind), key => new Lazy<PathWorldSpec>(
				() => Generate(key.Seed, key.Kind),
				LazyThreadSafetyMode.ExecutionAndPublication
			))
			.Value;

	public static PathWorldSpec Generate(ulong seedValue, WorldKind kind)
	{
		Dice dice = new Seed(seedValue).Dice();
		return kind switch
		{
			WorldKind.Plain => Scatter(dice, 1, false, 3, 26),
			WorldKind.Terrain => Scatter(dice, 1, true, 3, 26),
			WorldKind.Stacked => Scatter(dice, 3, false, 3, 26),
			WorldKind.StackedTerrain => Scatter(dice, 2, true, 3, 26),
			WorldKind.Tower => Scatter(dice, 4, false, 3, 14),
			WorldKind.Large => Scatter(dice, 1, false, 40, 141),
			_ => Maze(dice),
		};
	}

	private static PathWorldSpec Scatter(Dice dice, int layers, bool terrainCosts, int min, int max)
	{
		PathWorldSpec spec = new(Side(dice, min, max), Side(dice, min, max), layers);
		double density = dice.Range(0.0, 0.5);
		for (int index = 0; index < spec.Size; index++)
		{
			spec.Blocked[index] = dice.Chance(density);
			spec.Extra[index] = terrainCosts && dice.Chance(0.3) ? dice.Range(1, 40) : 0;
		}

		for (int block = max > 100 ? 12 : 0; block > 0; block--)
		{
			Wall(spec, dice);
		}

		for (int lower = 0; lower < layers - 1; lower++)
		{
			for (int stair = dice.Range(1, 5); stair > 0; stair--)
			{
				spec.AddStair(dice.Range(0, spec.Width), dice.Range(0, spec.Height), lower);
			}
		}

		return spec;
	}

	/// <summary>A random point; about one in fifty lies outside the world to exercise bad input.</summary>
	public static PathPoint RandomPoint(PathWorldSpec spec, Dice dice)
	{
		bool outside = dice.Chance(0.02);
		return new PathPoint(
			dice.Range(0, spec.Width) + (outside ? spec.Width : 0),
			dice.Range(0, spec.Height),
			dice.Range(0, spec.Layers)
		);
	}

	/// <summary>A random walkable tile, or null when the world has none.</summary>
	public static PathPoint? RandomWalkable(PathWorldSpec spec, Dice dice)
	{
		PathPoint[] open = Enumerable
			.Range(0, spec.Size)
			.Where(index => !spec.Blocked[index])
			.Select(spec.PointOf)
			.ToArray();
		return open.Length == 0 ? null : dice.Pick(open);
	}

	/// <summary>Mostly the given range, sometimes 1 or 2 tiles so thin maps are covered.</summary>
	private static int Side(Dice dice, int min, int max) =>
		min < 10 && dice.Chance(0.1) ? dice.Range(1, 3) : dice.Range(min, max);

	private static void Wall(PathWorldSpec spec, Dice dice)
	{
		int left = dice.Range(0, spec.Width);
		int top = dice.Range(0, spec.Height);
		int width = dice.Range(1, 30);
		int height = dice.Range(1, 30);
		for (int y = top; y < Math.Min(spec.Height, top + height); y++)
		{
			for (int x = left; x < Math.Min(spec.Width, left + width); x++)
			{
				spec.Block(x, y);
			}
		}
	}

	/// <summary>Depth-first maze on the odd tiles, then about 4 percent of the walls knocked out.</summary>
	private static PathWorldSpec Maze(Dice dice)
	{
		PathWorldSpec spec = new(Side(dice, 41, 141) | 1, Side(dice, 41, 141) | 1, 1);
		Array.Fill(spec.Blocked, true);
		Stack<(int X, int Y)> trail = new();
		trail.Push((1, 1));
		spec.Blocked[spec.Width + 1] = false;
		(int X, int Y)[] steps = [(2, 0), (-2, 0), (0, 2), (0, -2)];
		while (trail.Count > 0)
		{
			(int x, int y) = trail.Peek();
			(int X, int Y)[] options = steps
				.Where(step => IsUncarved(spec, x + step.X, y + step.Y))
				.ToArray();
			if (options.Length == 0)
			{
				trail.Pop();
				continue;
			}

			(int stepX, int stepY) = dice.Pick(options);
			spec.Blocked[(y + stepY / 2) * spec.Width + x + stepX / 2] = false;
			spec.Blocked[(y + stepY) * spec.Width + x + stepX] = false;
			trail.Push((x + stepX, y + stepY));
		}

		for (int index = 0; index < spec.Size; index++)
		{
			spec.Blocked[index] &= !dice.Chance(0.04);
		}

		return spec;
	}

	private static bool IsUncarved(PathWorldSpec spec, int x, int y) =>
		x > 0
		&& y > 0
		&& x < spec.Width - 1
		&& y < spec.Height - 1
		&& spec.Blocked[y * spec.Width + x];
}
