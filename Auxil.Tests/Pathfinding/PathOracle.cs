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
}
