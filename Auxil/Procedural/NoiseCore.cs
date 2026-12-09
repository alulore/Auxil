using System.Runtime.CompilerServices;
using Auxil.Randomness;

namespace Auxil.Procedural;

/// <summary>
/// The sampling kernels behind <see cref="Noise" /> and <see cref="Cells" />. Everything here uses
/// only +, -, *, /, comparisons, floor, abs, min, max and square root, which IEEE 754 defines
/// exactly, so every platform returns the same bits.
/// </summary>
/// <remarks>
/// Simplex noise follows Gustavson, "Simplex noise demystified" (2005), after Perlin's "Noise
/// hardware" (2001). Gradient (Perlin) noise follows Perlin, "Improving noise" (SIGGRAPH 2002).
/// Lattice hashing is a multiply-add-fmix hash of the integer coordinates, so there is no
/// permutation table that repeats.
/// </remarks>
internal static class NoiseCore
{
	internal const ulong PRIME_X = 0x9E3779B185EBCA87;
	internal const ulong PRIME_Y = 0xC2B2AE3D27D4EB4F;
	private const ulong PRIME_Z = 0x165667B19E3779F9;
	private const ulong FMIX_A = 0xFF51AFD7ED558CCD;
	private const ulong FMIX_B = 0xC4CEB9FE1A85EC53;

	private const double SKEW_2D = 0.36602540378443865;
	private const double UNSKEW_2D = 0.21132486540518713;
	private const double SKEW_3D = 1.0 / 3.0;
	private const double UNSKEW_3D = 1.0 / 6.0;
	private const double RADIUS_2D = 0.5;
	private const double RADIUS_3D = 0.6;
	private const double SIMPLEX_SCALE_2D = 99.0;
	private const double SIMPLEX_SCALE_3D = 32.5;
	private const double PERLIN_SCALE_2D = 1.4142135623730951;
	private const double LINE_SCALE = 2.0;
	private const double INT_SCALE = 1.0 / 2147483648.0;
	private const double UNIT_SCALE = 1.0 / 4294967296.0;

	/// <summary>Sixteen unit directions, evenly spaced, as x/y pairs.</summary>
	private static ReadOnlySpan<double> Directions2D =>
		[
			1.0,
			0.0,
			0.9238795325112867,
			0.3826834323650898,
			0.7071067811865476,
			0.7071067811865476,
			0.3826834323650898,
			0.9238795325112867,
			0.0,
			1.0,
			-0.3826834323650898,
			0.9238795325112867,
			-0.7071067811865476,
			0.7071067811865476,
			-0.9238795325112867,
			0.3826834323650898,
			-1.0,
			0.0,
			-0.9238795325112867,
			-0.3826834323650898,
			-0.7071067811865476,
			-0.7071067811865476,
			-0.3826834323650898,
			-0.9238795325112867,
			0.0,
			-1.0,
			0.3826834323650898,
			-0.9238795325112867,
			0.7071067811865476,
			-0.7071067811865476,
			0.9238795325112867,
			-0.3826834323650898,
		];

	/// <summary>The twelve cube-edge directions of Perlin 2002, padded to sixteen, as x/y/z triples.</summary>
	private static ReadOnlySpan<sbyte> Directions3D =>
		[
			1,
			1,
			0,
			-1,
			1,
			0,
			1,
			-1,
			0,
			-1,
			-1,
			0,
			1,
			0,
			1,
			-1,
			0,
			1,
			1,
			0,
			-1,
			-1,
			0,
			-1,
			0,
			1,
			1,
			0,
			-1,
			1,
			0,
			1,
			-1,
			0,
			-1,
			-1,
			1,
			1,
			0,
			-1,
			1,
			0,
			0,
			-1,
			1,
			0,
			-1,
			-1,
		];

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static ulong Hash(ulong key, long x, long y, long z) =>
		unchecked(Finish(key + ((ulong)x * PRIME_X) + ((ulong)y * PRIME_Y) + ((ulong)z * PRIME_Z)));

	/// <summary>The avalanche step of the hash, the 64-bit finalizer of MurmurHash3.</summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static ulong Finish(ulong h)
	{
		unchecked
		{
			h ^= h >> 33;
			h *= FMIX_A;
			h ^= h >> 33;
			h *= FMIX_B;
			return h ^ (h >> 33);
		}
	}

	/// <summary>A value in [0, 1) from the low 32 bits of a hash.</summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static double Unit(ulong hash) => (uint)hash * UNIT_SCALE;

	/// <summary>A value in [0, 1) from the high 32 bits of a hash.</summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static double UnitHigh(ulong hash) => (uint)(hash >> 32) * UNIT_SCALE;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static ulong LayerKey(ulong key, int layer) =>
		layer == 0 ? key : Mix.Draw(key, (ulong)layer);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static double Clamp(double value) => Math.Max(-1.0, Math.Min(1.0, value));

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static double Fade(double t) => t * t * t * (t * ((t * 6.0) - 15.0) + 10.0);

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static double Lerp(double a, double b, double t) => a + (t * (b - a));

	/// <summary>One gradient slope per lattice point, blended with the quintic fade.</summary>
	internal static double Line(ulong key, double x)
	{
		double floor = Math.Floor(x);
		long i = (long)floor;
		double f = x - floor;
		double g0 = (int)(Hash(key, i, 0, 0) >> 32) * INT_SCALE;
		double g1 = (int)(Hash(key, i + 1, 0, 0) >> 32) * INT_SCALE;
		return Clamp(LINE_SCALE * Lerp(g0 * f, g1 * (f - 1.0), Fade(f)));
	}

	/// <summary>One-dimensional gradient noise that repeats every <paramref name="cells" /> lattice cells.</summary>
	internal static double LineLooped(ulong key, double x, long cells)
	{
		double floor = Math.Floor(x);
		long i = (long)floor;
		double f = x - floor;
		long i0 = Wrap(i, cells);
		long i1 = Wrap(i + 1, cells);
		double g0 = (int)(Hash(key, i0, 0, 0) >> 32) * INT_SCALE;
		double g1 = (int)(Hash(key, i1, 0, 0) >> 32) * INT_SCALE;
		return Clamp(LINE_SCALE * Lerp(g0 * f, g1 * (f - 1.0), Fade(f)));
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static long Wrap(long index, long cells)
	{
		long r = index % cells;
		return r < 0 ? r + cells : r;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static double Corner2D(ulong hash, double x, double y)
	{
		double t = RADIUS_2D - (x * x) - (y * y);

		if (t <= 0.0)
		{
			return 0.0;
		}

		int index = (int)(hash >> 60) * 2;
		ReadOnlySpan<double> table = Directions2D;
		t *= t;
		return t * t * ((table[index] * x) + (table[index + 1] * y));
	}

	/// <summary>Two-dimensional simplex noise in [-1, 1].</summary>
	internal static double Simplex(ulong key, double x, double y)
	{
		double skew = (x + y) * SKEW_2D;
		double fi = Math.Floor(x + skew);
		double fj = Math.Floor(y + skew);
		long i = (long)fi;
		long j = (long)fj;
		double unskew = (fi + fj) * UNSKEW_2D;
		double x0 = x - (fi - unskew);
		double y0 = y - (fj - unskew);
		long i1 = x0 > y0 ? 1 : 0;
		long j1 = 1 - i1;
		double x1 = x0 - i1 + UNSKEW_2D;
		double y1 = y0 - j1 + UNSKEW_2D;
		double x2 = x0 - 1.0 + (2.0 * UNSKEW_2D);
		double y2 = y0 - 1.0 + (2.0 * UNSKEW_2D);
		double n =
			Corner2D(Hash(key, i, j, 0), x0, y0)
			+ Corner2D(Hash(key, i + i1, j + j1, 0), x1, y1)
			+ Corner2D(Hash(key, i + 1, j + 1, 0), x2, y2);
		return Clamp(SIMPLEX_SCALE_2D * n);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static double Corner3D(ulong hash, double x, double y, double z)
	{
		double t = RADIUS_3D - (x * x) - (y * y) - (z * z);

		if (t <= 0.0)
		{
			return 0.0;
		}

		int index = (int)(hash >> 60) * 3;
		ReadOnlySpan<sbyte> table = Directions3D;
		t *= t;
		return t * t * ((table[index] * x) + (table[index + 1] * y) + (table[index + 2] * z));
	}

	/// <summary>Picks the simplex corners to visit after the origin corner, from the order of the offsets.</summary>
	private static (long I1, long J1, long K1, long I2, long J2, long K2) Order(
		double x0,
		double y0,
		double z0
	)
	{
		if (x0 >= y0)
		{
			if (y0 >= z0)
			{
				return (1, 0, 0, 1, 1, 0);
			}

			return x0 >= z0 ? (1, 0, 0, 1, 0, 1) : (0, 0, 1, 1, 0, 1);
		}

		if (y0 < z0)
		{
			return (0, 0, 1, 0, 1, 1);
		}

		return x0 < z0 ? (0, 1, 0, 0, 1, 1) : (0, 1, 0, 1, 1, 0);
	}

	/// <summary>Three-dimensional simplex noise in [-1, 1].</summary>
	internal static double Simplex(ulong key, double x, double y, double z)
	{
		double skew = (x + y + z) * SKEW_3D;
		double fi = Math.Floor(x + skew);
		double fj = Math.Floor(y + skew);
		double fk = Math.Floor(z + skew);
		long i = (long)fi;
		long j = (long)fj;
		long k = (long)fk;
		double unskew = (fi + fj + fk) * UNSKEW_3D;
		double x0 = x - (fi - unskew);
		double y0 = y - (fj - unskew);
		double z0 = z - (fk - unskew);

		(long i1, long j1, long k1, long i2, long j2, long k2) = Order(x0, y0, z0);

		double x1 = x0 - i1 + UNSKEW_3D;
		double y1 = y0 - j1 + UNSKEW_3D;
		double z1 = z0 - k1 + UNSKEW_3D;
		double x2 = x0 - i2 + (2.0 * UNSKEW_3D);
		double y2 = y0 - j2 + (2.0 * UNSKEW_3D);
		double z2 = z0 - k2 + (2.0 * UNSKEW_3D);
		double x3 = x0 - 1.0 + (3.0 * UNSKEW_3D);
		double y3 = y0 - 1.0 + (3.0 * UNSKEW_3D);
		double z3 = z0 - 1.0 + (3.0 * UNSKEW_3D);
		double n =
			Corner3D(Hash(key, i, j, k), x0, y0, z0)
			+ Corner3D(Hash(key, i + i1, j + j1, k + k1), x1, y1, z1)
			+ Corner3D(Hash(key, i + i2, j + j2, k + k2), x2, y2, z2)
			+ Corner3D(Hash(key, i + 1, j + 1, k + 1), x3, y3, z3);
		return Clamp(SIMPLEX_SCALE_3D * n);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static double Dot2D(ulong hash, double x, double y)
	{
		int index = (int)(hash >> 60) * 2;
		ReadOnlySpan<double> table = Directions2D;
		return (table[index] * x) + (table[index + 1] * y);
	}

	/// <summary>
	/// Two-dimensional gradient noise in [-1, 1] that repeats every <paramref name="cellsX" /> by
	/// <paramref name="cellsY" /> lattice cells.
	/// </summary>
	internal static double GradientLooped(ulong key, double x, double y, long cellsX, long cellsY)
	{
		double floorX = Math.Floor(x);
		double floorY = Math.Floor(y);
		double fx = x - floorX;
		double fy = y - floorY;
		long x0 = Wrap((long)floorX, cellsX);
		long x1 = Wrap((long)floorX + 1, cellsX);
		long y0 = Wrap((long)floorY, cellsY);
		long y1 = Wrap((long)floorY + 1, cellsY);
		double n00 = Dot2D(Hash(key, x0, y0, 0), fx, fy);
		double n10 = Dot2D(Hash(key, x1, y0, 0), fx - 1.0, fy);
		double n01 = Dot2D(Hash(key, x0, y1, 0), fx, fy - 1.0);
		double n11 = Dot2D(Hash(key, x1, y1, 0), fx - 1.0, fy - 1.0);
		double u = Fade(fx);
		double v = Fade(fy);
		return Clamp(PERLIN_SCALE_2D * Lerp(Lerp(n00, n10, u), Lerp(n01, n11, u), v));
	}

	internal static double Fractal(
		ulong key,
		double x,
		int layers,
		double lacunarity,
		double persistence
	)
	{
		double sum = 0.0;
		double total = 0.0;
		double amplitude = 1.0;

		for (int layer = 0; layer < layers; layer++)
		{
			sum += amplitude * Line(LayerKey(key, layer), x);
			total += amplitude;
			amplitude *= persistence;
			x *= lacunarity;
		}

		return Clamp(sum / total);
	}

	internal static double Fractal(
		ulong key,
		double x,
		double y,
		int layers,
		double lacunarity,
		double persistence
	)
	{
		double sum = 0.0;
		double total = 0.0;
		double amplitude = 1.0;

		for (int layer = 0; layer < layers; layer++)
		{
			sum += amplitude * Simplex(LayerKey(key, layer), x, y);
			total += amplitude;
			amplitude *= persistence;
			x *= lacunarity;
			y *= lacunarity;
		}

		return Clamp(sum / total);
	}

	internal static double Fractal(
		ulong key,
		double x,
		double y,
		double z,
		int layers,
		double lacunarity,
		double persistence
	)
	{
		double sum = 0.0;
		double total = 0.0;
		double amplitude = 1.0;

		for (int layer = 0; layer < layers; layer++)
		{
			sum += amplitude * Simplex(LayerKey(key, layer), x, y, z);
			total += amplitude;
			amplitude *= persistence;
			x *= lacunarity;
			y *= lacunarity;
			z *= lacunarity;
		}

		return Clamp(sum / total);
	}

	internal static double Ridged(
		ulong key,
		double x,
		double y,
		int layers,
		double lacunarity,
		double persistence
	)
	{
		double sum = 0.0;
		double total = 0.0;
		double amplitude = 1.0;
		double weight = 1.0;

		for (int layer = 0; layer < layers; layer++)
		{
			double signal = 1.0 - Math.Abs(Simplex(LayerKey(key, layer), x, y));
			signal *= signal;
			sum += amplitude * weight * signal;
			total += amplitude;
			weight = Math.Min(1.0, signal * 2.0);
			amplitude *= persistence;
			x *= lacunarity;
			y *= lacunarity;
		}

		return Math.Max(0.0, Math.Min(1.0, sum / total));
	}

	internal static double Turbulence(
		ulong key,
		double x,
		double y,
		int layers,
		double lacunarity,
		double persistence
	)
	{
		double sum = 0.0;
		double total = 0.0;
		double amplitude = 1.0;

		for (int layer = 0; layer < layers; layer++)
		{
			sum += amplitude * Math.Abs(Simplex(LayerKey(key, layer), x, y));
			total += amplitude;
			amplitude *= persistence;
			x *= lacunarity;
			y *= lacunarity;
		}

		return Math.Min(1.0, sum / total);
	}
}
