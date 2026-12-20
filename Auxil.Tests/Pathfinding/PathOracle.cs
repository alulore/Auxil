using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>
/// Reference shortest-path search, written to be obviously correct rather than fast: settle the
/// cheapest queued tile and relax every legal step from it.
/// </summary>
public static class PathOracle
{
	public const int Unreachable = -1;

	private static readonly (int X, int Y, int Layer)[] Moves =
	[
		(1, 0, 0),
		(1, 1, 0),
		(0, 1, 0),
		(-1, 1, 0),
		(-1, 0, 0),
		(-1, -1, 0),
		(0, -1, 0),
		(1, -1, 0),
		(0, 0, 1),
		(0, 0, -1),
	];

	private static readonly (int Column, int Row)[] ForwardMoves = [(1, 0), (0, 1), (1, 1)];

	/// <summary>
	/// <see cref="Distances"/>, worked out once per world and source and then shared by every test
	/// that asks. Only for worlds nothing edits afterwards. Callers must not change the returned array.
	/// </summary>
	public static int[] SharedDistances(PathWorldSpec spec, PathPoint source) =>
		spec
			.Remembered.GetOrAdd(spec.Index(source), _ => new Lazy<int[]>(
				() => Distances(spec, source),
				LazyThreadSafetyMode.ExecutionAndPublication
			))
			.Value;

	/// <summary>Cheapest cost from the source to every tile index, or <see cref="Unreachable"/>.</summary>
	public static int[] Distances(PathWorldSpec spec, PathPoint source)
	{
		int[] best = new int[spec.Size];
		Array.Fill(best, int.MaxValue);
		best[spec.Index(source)] = 0;
		PriorityQueue<int, int> queue = new();
		queue.Enqueue(spec.Index(source), 0);

		while (queue.TryDequeue(out int current, out int cost))
		{
			if (cost > best[current])
			{
				continue;
			}

			PathPoint from = spec.PointOf(current);
			foreach ((int x, int y, int layer) in Moves)
			{
				PathPoint to = new(from.X + x, from.Y + y, from.Layer + layer);
				if (!spec.IsLegalStep(from, to))
				{
					continue;
				}

				int target = spec.Index(to);
				if (cost + spec.StepCost(from, to) < best[target])
				{
					best[target] = cost + spec.StepCost(from, to);
					queue.Enqueue(target, best[target]);
				}
			}
		}

		return best.Select(value => value == int.MaxValue ? Unreachable : value).ToArray();
	}

	public static int Distance(PathWorldSpec spec, PathPoint from, PathPoint to) =>
		Distances(spec, from)[spec.Index(to)];

	/// <summary>Cost of a route made of single legal steps, or -1 when a step is illegal.</summary>
	public static int WalkCost(PathWorldSpec spec, IReadOnlyList<PathPoint> steps)
	{
		int cost = 0;
		for (int i = 1; i < steps.Count; i++)
		{
			if (!spec.IsLegalStep(steps[i - 1], steps[i]))
			{
				return -1;
			}

			cost += spec.StepCost(steps[i - 1], steps[i]);
		}

		return cost;
	}

	/// <summary>
	/// Cheapest cost of a route that only moves toward the target on one layer (every step shrinks
	/// the distance on x, y or both), or <see cref="Unreachable"/>. The octile distance is a lower
	/// bound for any route and only such routes can reach it, so this equals the octile distance
	/// exactly when the true cheapest route does; it searches the box between the two tiles, not
	/// the whole world.
	/// </summary>
	public static int StraightRunCost(PathWorldSpec spec, PathPoint from, PathPoint to)
	{
		if (from.Layer != to.Layer)
		{
			return Unreachable;
		}

		int stepX = Math.Sign(to.X - from.X);
		int stepY = Math.Sign(to.Y - from.Y);
		int columns = Math.Abs(to.X - from.X) + 1;
		int rows = Math.Abs(to.Y - from.Y) + 1;
		int[,] best = new int[columns, rows];
		for (int column = 0; column < columns; column++)
		{
			for (int row = 0; row < rows; row++)
			{
				best[column, row] = int.MaxValue;
			}
		}

		best[0, 0] = 0;
		for (int column = 0; column < columns; column++)
		{
			for (int row = 0; row < rows; row++)
			{
				if (best[column, row] == int.MaxValue)
				{
					continue;
				}

				PathPoint here = new(from.X + column * stepX, from.Y + row * stepY, from.Layer);
				foreach ((int addColumn, int addRow) in ForwardMoves)
				{
					int nextColumn = column + addColumn;
					int nextRow = row + addRow;
					PathPoint next = new(
						here.X + addColumn * stepX,
						here.Y + addRow * stepY,
						here.Layer
					);
					if (nextColumn < columns && nextRow < rows && spec.IsLegalStep(here, next))
					{
						best[nextColumn, nextRow] = Math.Min(
							best[nextColumn, nextRow],
							best[column, row] + spec.StepCost(here, next)
						);
					}
				}
			}
		}

		int cost = best[columns - 1, rows - 1];
		return cost == int.MaxValue ? Unreachable : cost;
	}
}
