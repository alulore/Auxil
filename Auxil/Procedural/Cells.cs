using System.Numerics;
using System.Runtime.CompilerServices;
using Auxil.Randomness;

namespace Auxil.Procedural;

/// <summary>
/// Cellular (Worley, Voronoi) noise: space is split into regions, each owned by one scattered
/// feature point. Use it for biomes, provinces, cracked ground and stone walls. Identical on every
/// platform for the same seed. Sampling never allocates. Immutable and thread-safe.
/// </summary>
/// <remarks>
/// After Worley, "A cellular texture basis function" (SIGGRAPH 1996). Each grid cell holds one
/// feature point, jittered inside the cell by the cell's lattice hash. The 3×3 block of cells around
/// a position is searched, and the 5×5 block when the nearest point there is farther than one cell
/// size, so <see cref="CellHit.Distance" /> is always exact. <see cref="CellHit.SecondDistance" />
/// is exact whenever it is at most one cell size, which is nearly always; far from every point it
/// may be slightly too large.
/// </remarks>
[PublicAPI]
public sealed class Cells
{
	private const ulong CELLS_SALT = 0x43454C4C53C0FFEE;

	/// <summary>Creates cellular noise for a seed.</summary>
	/// <param name="seed">The seed that decides where the feature points are.</param>
	/// <param name="cellSize">The width of one grid cell, which holds exactly one feature point.</param>
	public Cells(Seed seed, double cellSize = 1)
	{
		if (!double.IsFinite(cellSize) || cellSize <= 0)
		{
			throw new ArgumentOutOfRangeException(
				nameof(cellSize),
				cellSize,
				"The cell size must be finite and greater than zero."
			);
		}

		Seed = seed;
		CellSize = cellSize;
		Key = Mix.Combine(seed.Value, CELLS_SALT);
	}

	/// <summary>The seed that decides where the feature points are.</summary>
	public Seed Seed { get; }

	/// <summary>The width of one grid cell.</summary>
	public double CellSize { get; }

	internal ulong Key { get; }

	/// <summary>Finds the feature points nearest to a position.</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	public CellHit At(double x, double y)
	{
		double px = x / CellSize;
		double py = y / CellSize;
		double floorX = Math.Floor(px);
		double floorY = Math.Floor(py);
		long cx = (long)floorX;
		long cy = (long)floorY;
		Nearest nearest = Nearest.Empty;
		Scan(ref nearest, px, py, cx, cy, 1);

		if (nearest.First > 1.0)
		{
			nearest = Nearest.Empty;
			Scan(ref nearest, px, py, cx, cy, 2);
		}

		return new CellHit(
			nearest.Id,
			new Vector2((float)(nearest.X * CellSize), (float)(nearest.Y * CellSize)),
			Math.Sqrt(nearest.First) * CellSize,
			Math.Sqrt(nearest.Second) * CellSize
		);
	}

	/// <summary>Finds the feature points nearest to a position.</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	public CellHit At(float x, float y) => At((double)x, y);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private void Scan(ref Nearest nearest, double px, double py, long cx, long cy, int radius)
	{
		ulong rowStep = unchecked((ulong)(cy - radius) * NoiseCore.PRIME_Y);
		ulong columnStart = unchecked((ulong)(cx - radius) * NoiseCore.PRIME_X);

		for (long j = cy - radius; j <= cy + radius; j++)
		{
			ulong row = unchecked(Key + rowStep);
			ulong column = columnStart;

			for (long i = cx - radius; i <= cx + radius; i++)
			{
				ulong hash = NoiseCore.Finish(unchecked(row + column));
				double fx = i + NoiseCore.Unit(hash);
				double fy = j + NoiseCore.UnitHigh(hash);
				double dx = fx - px;
				double dy = fy - py;
				nearest.Add(hash, fx, fy, (dx * dx) + (dy * dy));
				column = unchecked(column + NoiseCore.PRIME_X);
			}

			rowStep = unchecked(rowStep + NoiseCore.PRIME_Y);
		}
	}

	private struct Nearest
	{
		internal static readonly Nearest Empty = new()
		{
			First = double.PositiveInfinity,
			Second = double.PositiveInfinity,
		};

		internal double First;
		internal double Second;
		internal double X;
		internal double Y;
		internal ulong Id;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal void Add(ulong id, double x, double y, double squared)
		{
			if (squared < First)
			{
				Second = First;
				First = squared;
				Id = id;
				X = x;
				Y = y;
			}
			else if (squared < Second)
			{
				Second = squared;
			}
		}
	}
}
