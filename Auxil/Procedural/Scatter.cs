using System.Numerics;
using Auxil.Randomness;

namespace Auxil.Procedural;

/// <summary>
/// Evenly spaced random points: trees in a forest, villages on a map, stars in a sky. No two points
/// are closer than the minimum distance, yet the pattern looks natural rather than gridded.
/// </summary>
/// <remarks>
/// After Bridson, "Fast Poisson disk sampling in arbitrary dimensions" (SIGGRAPH 2007 sketches). A
/// background grid of cell size <c>minDistance / √2</c> holds at most one point per cell, so a
/// neighbour check looks at a 5×5 block. To avoid trigonometry, which differs between platforms,
/// candidates are drawn uniformly in the square around an active point and kept when they fall in
/// the ring between one and two minimum distances.
/// </remarks>
[PublicAPI]
public static class Scatter
{
	private const int START_TRIES = 1000;
	private const int NEIGHBOUR_REACH = 2;
	private const double SQRT_2 = 1.4142135623730951;

	/// <summary>
	/// Scatters points over a rectangle from <c>(0, 0)</c> to <c>(width, height)</c>. The same dice
	/// state gives the same points in the same order, and the dice is advanced.
	/// </summary>
	/// <param name="dice">The dice that decides every point.</param>
	/// <param name="width">The width of the area, greater than zero.</param>
	/// <param name="height">The height of the area, greater than zero.</param>
	/// <param name="minDistance">The smallest distance between two points, greater than zero.</param>
	/// <param name="attempts">How many candidates to try around a point before giving up on it. 30 is a good value.</param>
	/// <param name="allowed">
	/// Optional filter: a point is only used where it returns true, for example to keep points out of
	/// water. Spreading starts from the first allowed spot found and grows from there, so regions
	/// the filter cuts off from it by a gap wider than two minimum distances stay empty.
	/// </param>
	/// <returns>The points in the order they were found. Empty if the filter never allowed a start.</returns>
	public static IReadOnlyList<Vector2> Points(
		Dice dice,
		float width,
		float height,
		float minDistance,
		int attempts = 30,
		Func<Vector2, bool>? allowed = null
	)
	{
		ArgumentNullException.ThrowIfNull(dice);
		ThrowIfNotPositive(width, nameof(width));
		ThrowIfNotPositive(height, nameof(height));
		ThrowIfNotPositive(minDistance, nameof(minDistance));
		ArgumentOutOfRangeException.ThrowIfLessThan(attempts, 1);

		Sampler sampler = new(width, height, minDistance, allowed);

		if (!TryStart(dice, width, height, allowed, out Vector2 first))
		{
			return sampler.Points;
		}

		sampler.Place(first);

		while (sampler.Active.Count > 0)
		{
			int slot = dice.Range(0, sampler.Active.Count);
			Vector2 centre = sampler.Points[sampler.Active[slot]];
			bool found = false;

			for (int attempt = 0; attempt < attempts && !found; attempt++)
			{
				Vector2 candidate = Candidate(dice, centre, minDistance);
				found = sampler.Fits(candidate);

				if (found)
				{
					sampler.Place(candidate);
				}
			}

			if (!found)
			{
				sampler.Active[slot] = sampler.Active[^1];
				sampler.Active.RemoveAt(sampler.Active.Count - 1);
			}
		}

		return sampler.Points;
	}

	private static bool TryStart(
		Dice dice,
		float width,
		float height,
		Func<Vector2, bool>? allowed,
		out Vector2 start
	)
	{
		for (int attempt = 0; attempt < START_TRIES; attempt++)
		{
			start = new Vector2(dice.Float() * width, dice.Float() * height);

			if (start.X < width && start.Y < height && (allowed is null || allowed(start)))
			{
				return true;
			}
		}

		start = default;
		return false;
	}

	private static Vector2 Candidate(Dice dice, Vector2 centre, float minDistance)
	{
		float reach = 2 * minDistance;
		float inner = minDistance * minDistance;
		float outer = reach * reach;

		while (true)
		{
			float dx = dice.Range(-reach, reach);
			float dy = dice.Range(-reach, reach);
			float squared = (dx * dx) + (dy * dy);

			if (squared >= inner && squared <= outer)
			{
				return new Vector2(centre.X + dx, centre.Y + dy);
			}
		}
	}

	private static void ThrowIfNotPositive(float value, string name)
	{
		if (!float.IsFinite(value) || value <= 0)
		{
			throw new ArgumentOutOfRangeException(
				name,
				value,
				"The value must be finite and greater than zero."
			);
		}
	}

	private sealed class Sampler
	{
		private readonly float _width;
		private readonly float _height;
		private readonly float _minDistance;
		private readonly Func<Vector2, bool>? _allowed;
		private readonly double _cell;
		private readonly int _columns;
		private readonly int _rows;
		private readonly int[] _grid;

		internal Sampler(float width, float height, float minDistance, Func<Vector2, bool>? allowed)
		{
			_width = width;
			_height = height;
			_minDistance = minDistance;
			_allowed = allowed;
			_cell = minDistance / SQRT_2;
			_columns = (int)Math.Ceiling(width / _cell);
			_rows = (int)Math.Ceiling(height / _cell);
			_grid = new int[checked(_columns * _rows)];
		}

		internal List<Vector2> Points { get; } = [];

		internal List<int> Active { get; } = [];

		internal void Place(Vector2 point)
		{
			Points.Add(point);
			Active.Add(Points.Count - 1);
			_grid[(CellRow(point.Y) * _columns) + CellColumn(point.X)] = Points.Count;
		}

		internal bool Fits(Vector2 point)
		{
			if (point.X < 0 || point.X >= _width || point.Y < 0 || point.Y >= _height)
			{
				return false;
			}

			if (_allowed is not null && !_allowed(point))
			{
				return false;
			}

			return !HasNeighbour(point);
		}

		private bool HasNeighbour(Vector2 point)
		{
			int column = CellColumn(point.X);
			int row = CellRow(point.Y);
			int lastRow = Math.Min(_rows - 1, row + NEIGHBOUR_REACH);
			int lastColumn = Math.Min(_columns - 1, column + NEIGHBOUR_REACH);
			float limit = _minDistance * _minDistance;

			for (int j = Math.Max(0, row - NEIGHBOUR_REACH); j <= lastRow; j++)
			{
				for (int i = Math.Max(0, column - NEIGHBOUR_REACH); i <= lastColumn; i++)
				{
					int stored = _grid[(j * _columns) + i];

					if (stored != 0 && Vector2.DistanceSquared(Points[stored - 1], point) < limit)
					{
						return true;
					}
				}
			}

			return false;
		}

		private int CellColumn(float x) => Math.Min(_columns - 1, (int)(x / _cell));

		private int CellRow(float y) => Math.Min(_rows - 1, (int)(y / _cell));
	}
}
