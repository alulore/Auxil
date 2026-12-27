using Auxil.Pathfinding.Engine;

namespace Auxil.Pathfinding;

/// <summary>
/// Shortens a route by dropping waypoints that can be skipped. If a straight walk from A to C is
/// clear, the detour through B adds nothing. Smoothing never changes the route's cost: a straight
/// replacement is only used when every tile on it is walkable normal ground, which is exactly when
/// the straight walk costs the same as the steps it replaces.
/// </summary>
public static class PathSmoother
{
	/// <summary>Returns a shorter waypoint list for the same route.</summary>
	/// <param name="map">The map the route lives on.</param>
	/// <param name="path">The route, start to goal.</param>
	public static IReadOnlyList<PathPoint> Smooth(PathMap map, IReadOnlyList<PathPoint> path)
	{
		ArgumentNullException.ThrowIfNull(map);
		ArgumentNullException.ThrowIfNull(path);
		return Smooth((IPathWorld)map, path);
	}

	/// <summary>
	/// Smooths a route. When <paramref name="pathIsCheapest"/> is set, the route is known to be the
	/// cheapest one, so a straight line can only replace a stretch that already costs exactly the
	/// straight-line cost. Only a prefix of the route can qualify, and comparing two numbers rules
	/// out the rest without walking the line, which keeps long winding routes from going quadratic.
	/// </summary>
	internal static IReadOnlyList<PathPoint> Smooth(
		IPathWorld world,
		IReadOnlyList<PathPoint> path,
		bool pathIsCheapest = false
	)
	{
		if (path.Count <= 2)
		{
			return path;
		}

		int[]? walked = pathIsCheapest ? CostAlong(world, path) : null;
		List<PathPoint> smoothed = [with(path.Count), path[0]];
		int anchor = 0;
		while (anchor < path.Count - 1)
		{
			int next = anchor + 1;
			int farthest = walked is null
				? path.Count - 1
				: FarthestStraightCandidate(path, anchor);
			for (int candidate = farthest; candidate > anchor + 1; candidate--)
			{
				if (
					(
						walked is null
						|| walked[candidate] - walked[anchor]
							== StraightCost(path[anchor], path[candidate])
					) && HasLineOfSight(world, path[anchor], path[candidate])
				)
				{
					next = candidate;
					break;
				}
			}

			smoothed.Add(path[next]);
			anchor = next;
		}

		return smoothed;
	}

	/// <summary>
	/// The last route point a cheapest route can reach from the anchor along a straight run: a
	/// cheapest stretch that is also a straight walk takes exactly as many steps as the larger
	/// of its two offsets. That gap only ever widens along the route (one step moves the offset
	/// by at most one), so scanning stops at the first point where it opens.
	/// </summary>
	private static int FarthestStraightCandidate(IReadOnlyList<PathPoint> path, int anchor)
	{
		PathPoint from = path[anchor];
		int last = anchor + 1;
		while (
			last + 1 < path.Count
			&& path[last + 1].Layer == from.Layer
			&& last + 1 - anchor
				== Math.Max(
					Math.Abs(path[last + 1].X - from.X),
					Math.Abs(path[last + 1].Y - from.Y)
				)
		)
		{
			last++;
		}

		return last;
	}

	/// <summary>Cost of walking the route from its start to each point, extra terrain costs included.</summary>
	private static int[] CostAlong(IPathWorld world, IReadOnlyList<PathPoint> path)
	{
		int[] walked = new int[path.Count];
		for (int i = 1; i < path.Count; i++)
		{
			bool diagonal =
				path[i].Layer == path[i - 1].Layer
				&& path[i].X != path[i - 1].X
				&& path[i].Y != path[i - 1].Y;
			walked[i] =
				walked[i - 1] + (diagonal ? 14 : 10) + world.ExtraCosts[world.ToIndex(path[i])];
		}

		return walked;
	}

	/// <summary>Cost of a straight walk over plain ground between two points on one layer; never matches across layers.</summary>
	private static int StraightCost(PathPoint from, PathPoint to) =>
		from.Layer == to.Layer ? Grid.Octile(to.X - from.X, to.Y - from.Y) : -1;

	/// <summary>
	/// True when a straight walk between the two points is possible: every step is legal under the
	/// map's movement rules, every tile entered is normal ground, and an agent walking the exact
	/// straight line between the tile centres only touches walkable tiles (no corner clipping).
	/// </summary>
	/// <param name="map">The map to walk on.</param>
	/// <param name="from">First point.</param>
	/// <param name="to">Second point.</param>
	public static bool HasLineOfSight(PathMap map, PathPoint from, PathPoint to)
	{
		ArgumentNullException.ThrowIfNull(map);
		return HasLineOfSight((IPathWorld)map, from, to);
	}

	/// <summary>A shortcut never crosses layers; stairs are the only way up or down.</summary>
	private static bool HasLineOfSight(IPathWorld world, PathPoint from, PathPoint to)
	{
		if (!world.Contains(from) || !world.Contains(to))
		{
			return false;
		}

		if (from == to)
		{
			return true;
		}

		if (from.Layer != to.Layer)
		{
			return false;
		}

		int layer = from.Layer;
		int x = from.X;
		int y = from.Y;
		int deltaX = Math.Abs(to.X - x);
		int deltaY = Math.Abs(to.Y - y);
		int stepX = Math.Sign(to.X - x);
		int stepY = Math.Sign(to.Y - y);
		int error = deltaX - deltaY;

		while (x != to.X || y != to.Y)
		{
			int doubledError = 2 * error;
			int nextX = x;
			int nextY = y;
			if (doubledError > -deltaY)
			{
				error -= deltaY;
				nextX += stepX;
			}

			if (doubledError < deltaX)
			{
				error += deltaX;
				nextY += stepY;
			}

			if (!CanStep(world, layer, x, y, nextX, nextY))
			{
				return false;
			}

			x = nextX;
			y = nextY;
		}

		return LineIsClear(from, to, new LayerBlocks(world.Grid, layer));
	}

	/// <summary>
	/// True when an agent walking the exact straight segment between the two tile centres only
	/// touches walkable tiles. Every tile the segment crosses must be walkable. Where the segment
	/// passes exactly through a tile corner it also touches the two tiles beside that corner; those
	/// follow the map's diagonal rule, so one of them may be blocked but not both.
	/// </summary>
	internal static bool LineIsClear<TBlocks>(PathPoint from, PathPoint to, TBlocks blocks)
		where TBlocks : struct, ITileBlocks
	{
		int x = from.X;
		int y = from.Y;
		int deltaX = Math.Abs(to.X - x);
		int deltaY = Math.Abs(to.Y - y);
		int stepX = Math.Sign(to.X - x);
		int stepY = Math.Sign(to.Y - y);
		int crossedX = 0;
		int crossedY = 0;
		while (crossedX < deltaX || crossedY < deltaY)
		{
			long edgeOrder = (2L * crossedX + 1) * deltaY - (2L * crossedY + 1) * deltaX;
			if (edgeOrder == 0)
			{
				if (blocks.IsBlocked(x + stepX, y) && blocks.IsBlocked(x, y + stepY))
				{
					return false;
				}

				x += stepX;
				y += stepY;
				crossedX++;
				crossedY++;
			}
			else if (edgeOrder < 0)
			{
				x += stepX;
				crossedX++;
			}
			else
			{
				y += stepY;
				crossedY++;
			}

			if (blocks.IsBlocked(x, y))
			{
				return false;
			}
		}

		return true;
	}

	private static bool CanStep(IPathWorld world, int layer, int x, int y, int nextX, int nextY)
	{
		int direction = Grid.DirectionOf(nextX - x, nextY - y);
		if (direction < 0)
		{
			return false;
		}

		Grid grid = world.Grid;
		int currentId = grid.Index(x, y, layer);
		return grid.TryStep(currentId, x, y, layer, direction, out int neighborId)
			&& world.ExtraCosts[neighborId] == 0;
	}

	private readonly struct LayerBlocks(Grid grid, int layer) : ITileBlocks
	{
		public bool IsBlocked(int x, int y) => grid.Cells[grid.Index(x, y, layer)] == Grid.BLOCKED;
	}
}
