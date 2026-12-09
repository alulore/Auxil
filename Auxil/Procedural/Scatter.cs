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
	/// water. Spreading starts from the first allowed spot found and grows from there. Regions the
	/// filter cuts off from it are found afterwards by trying every cell the growth missed.
	/// </param>
	/// <returns>The points in the order they were found. Empty if the filter allows nowhere a point fits.</returns>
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

		if (TryStart(dice, width, height, allowed, out Vector2 first))
		{
			sampler.Place(first);
			Grow(sampler, dice, attempts, minDistance);
		}

		FillGaps(sampler, dice, attempts, minDistance);

		return sampler.Points;
	}

	private static void Grow(Sampler sampler, Dice dice, int attempts, float minDistance)
	{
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
	}

	/// <summary>
	/// Walks the background grid row by row. Wherever a cell has room for a point that growth never
	/// reached, such as the far side of a masked-out strip, it tries random spots in that cell and
	/// grows again from the first that fits.
	/// </summary>
	private static void FillGaps(Sampler sampler, Dice dice, int attempts, float minDistance)
	{
		for (int row = 0; row < sampler.Rows; row++)
		{
			for (int column = 0; column < sampler.Columns; column++)
			{
				if (sampler.CanHold(column, row) && TrySeed(sampler, dice, attempts, column, row))
				{
					Grow(sampler, dice, attempts, minDistance);
				}
			}
		}
	}

	private static bool TrySeed(Sampler sampler, Dice dice, int attempts, int column, int row)
	{
		for (int attempt = 0; attempt < attempts; attempt++)
		{
			Vector2 candidate = sampler.RandomIn(dice, column, row);

			if (sampler.Fits(candidate))
			{
				sampler.Place(candidate);
				return true;
			}
		}

		return false;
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
		private readonly int[] _grid;

		internal Sampler(float width, float height, float minDistance, Func<Vector2, bool>? allowed)
		{
			_width = width;
			_height = height;
			_minDistance = minDistance;
			_allowed = allowed;
			_cell = minDistance / SQRT_2;
			Columns = (int)Math.Ceiling(width / _cell);
			Rows = (int)Math.Ceiling(height / _cell);
			_grid = new int[checked(Columns * Rows)];
		}

		internal int Columns { get; }

		internal int Rows { get; }

		internal List<Vector2> Points { get; } = [];

		internal List<int> Active { get; } = [];

		internal void Place(Vector2 point)
		{
			Points.Add(point);
			Active.Add(Points.Count - 1);
			_grid[(CellRow(point.Y) * Columns) + CellColumn(point.X)] = Points.Count;
		}

		/// <summary>True when the cell is empty and no single point already covers all of it.</summary>
		internal bool CanHold(int column, int row) =>
			_grid[(row * Columns) + column] == 0 && !IsCovered(column, row);

		internal Vector2 RandomIn(Dice dice, int column, int row) =>
			new((float)((column + dice.Double()) * _cell), (float)((row + dice.Double()) * _cell));

		internal bool Fits(Vector2 point)
		{
			if (point.X < 0 || point.X >= _width || point.Y < 0 || point.Y >= _height)
			{
				return false;
			}

			return !HasNeighbour(point) && (_allowed is null || _allowed(point));
		}

		private bool IsCovered(int column, int row)
		{
			double left = column * _cell;
			double top = row * _cell;
			double limit = (double)_minDistance * _minDistance;
			int lastRow = Math.Min(Rows - 1, row + NEIGHBOUR_REACH);
			int lastColumn = Math.Min(Columns - 1, column + NEIGHBOUR_REACH);

			for (int j = Math.Max(0, row - NEIGHBOUR_REACH); j <= lastRow; j++)
			{
				for (int i = Math.Max(0, column - NEIGHBOUR_REACH); i <= lastColumn; i++)
				{
					int stored = _grid[(j * Columns) + i];

					if (stored != 0 && FarthestCorner(Points[stored - 1], left, top) < limit)
					{
						return true;
					}
				}
			}

			return false;
		}

		private double FarthestCorner(Vector2 point, double left, double top)
		{
			double dx = Math.Max(Math.Abs(point.X - left), Math.Abs(point.X - (left + _cell)));
			double dy = Math.Max(Math.Abs(point.Y - top), Math.Abs(point.Y - (top + _cell)));

			return (dx * dx) + (dy * dy);
		}

		private bool HasNeighbour(Vector2 point)
		{
			int column = CellColumn(point.X);
			int row = CellRow(point.Y);
			int lastRow = Math.Min(Rows - 1, row + NEIGHBOUR_REACH);
			int lastColumn = Math.Min(Columns - 1, column + NEIGHBOUR_REACH);
			float limit = _minDistance * _minDistance;

			for (int j = Math.Max(0, row - NEIGHBOUR_REACH); j <= lastRow; j++)
			{
				for (int i = Math.Max(0, column - NEIGHBOUR_REACH); i <= lastColumn; i++)
				{
					int stored = _grid[(j * Columns) + i];

					if (stored != 0 && Vector2.DistanceSquared(Points[stored - 1], point) < limit)
					{
						return true;
					}
				}
			}

			return false;
		}

		private int CellColumn(float x) => Math.Min(Columns - 1, (int)(x / _cell));

		private int CellRow(float y) => Math.Min(Rows - 1, (int)(y / _cell));
	}
}
