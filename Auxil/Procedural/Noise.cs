using Auxil.Randomness;

namespace Auxil.Procedural;

/// <summary>
/// Smooth, repeatable gradient noise for terrain, clouds, wobble and anything else that should vary
/// gently from place to place. The same seed and coordinates give the same value on every platform,
/// so a saved world can be rebuilt exactly. Sampling never allocates. Immutable and thread-safe.
/// </summary>
/// <remarks>
/// <para>
/// 1D is gradient noise, 2D and 3D are simplex noise. Both are written from the published
/// descriptions: Perlin, "Improving noise" (SIGGRAPH 2002), and Gustavson, "Simplex noise
/// demystified" (2005). Lattice cells are hashed from their integer coordinates, so the pattern
/// never repeats the way a 256-entry permutation table does. Only exactly rounded floating point
/// operations are used, so results are identical on every machine. The float overloads compute in
/// double and round once at the end.
/// </para>
/// <para>
/// Changing any constant or the hashing changes every value, so treat the output as saved data.
/// </para>
/// </remarks>
[PublicAPI]
public sealed class Noise
{
	private const ulong NOISE_SALT = 0x4E4F495345C0FFEE;
	private const ulong WARP_X = 0x57415250580001;
	private const ulong WARP_Y = 0x57415250590002;
	private const ulong WARP_Z = 0x574152505A0003;
	private readonly ulong _key;
	private readonly ulong _warpX;
	private readonly ulong _warpY;
	private readonly ulong _warpZ;

	/// <summary>Creates noise for a seed. Set the other settings with an object initializer.</summary>
	/// <param name="seed">The seed that decides every value.</param>
	/// <param name="frequency">How many noise features fit in one unit. Higher is busier.</param>
	public Noise(Seed seed, double frequency = 1)
	{
		Seed = seed;
		Frequency = frequency;
		_key = Mix.Combine(seed.Value, NOISE_SALT);
		_warpX = Mix.Combine(_key, WARP_X);
		_warpY = Mix.Combine(_key, WARP_Y);
		_warpZ = Mix.Combine(_key, WARP_Z);
	}

	/// <summary>The seed that decides every value.</summary>
	public Seed Seed { get; }

	/// <summary>How many noise features fit in one unit. Finite and greater than zero.</summary>
	public double Frequency
	{
		get;
		init
		{
			ThrowIfBadSetting(value, nameof(Frequency));
			field = value;
		}
	}

	/// <summary>How many layers <c>Layered</c>, <c>Ridged</c>, <c>Turbulence</c>, <c>Warped</c> and <c>FillLayered</c> add. At least 1, 4 by default.</summary>
	public int Layers
	{
		get;
		init
		{
			ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
			field = value;
		}
	} = 4;

	/// <summary>How much finer each layer is than the last. Finite and greater than zero, 2 by default.</summary>
	public double Lacunarity
	{
		get;
		init
		{
			ThrowIfBadSetting(value, nameof(Lacunarity));
			field = value;
		}
	} = 2;

	/// <summary>How much of the amplitude each layer keeps from the last. Finite and greater than zero, 0.5 by default.</summary>
	public double Persistence
	{
		get;
		init
		{
			ThrowIfBadSetting(value, nameof(Persistence));
			field = value;
		}
	} = 0.5;

	/// <summary>
	/// How far <c>Warped</c> shifts a position at most, in the same units as the position. Finite, 1
	/// by default. Zero turns the warp off.
	/// </summary>
	public double WarpStrength
	{
		get;
		init
		{
			if (!double.IsFinite(value))
			{
				throw new ArgumentOutOfRangeException(
					nameof(value),
					value,
					"The value must be finite."
				);
			}

			field = value;
		}
	} = 1;

	/// <summary>One-dimensional gradient noise in [-1, 1].</summary>
	/// <param name="x">The position.</param>
	public double At(double x) => NoiseCore.Line(_key, x * Frequency);

	/// <summary>One-dimensional gradient noise in [-1, 1].</summary>
	/// <param name="x">The position.</param>
	public float At(float x) => (float)At((double)x);

	/// <summary>Two-dimensional simplex noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	public double At(double x, double y) => NoiseCore.Simplex(_key, x * Frequency, y * Frequency);

	/// <summary>Two-dimensional simplex noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	public float At(float x, float y) => (float)At((double)x, y);

	/// <summary>Three-dimensional simplex noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="z">The z position.</param>
	public double At(double x, double y, double z) =>
		NoiseCore.Simplex(_key, x * Frequency, y * Frequency, z * Frequency);

	/// <summary>Three-dimensional simplex noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="z">The z position.</param>
	public float At(float x, float y, float z) => (float)At((double)x, y, z);

	/// <summary>
	/// Fractal noise: <see cref="Layers" /> layers of 1D noise, each finer and fainter than the last,
	/// so a hill has bumps and the bumps have grit. The sum is divided by the total amplitude, so it
	/// stays in [-1, 1]. One layer equals <see cref="At(double)" />.
	/// </summary>
	/// <param name="x">The position.</param>
	public double Layered(double x) =>
		NoiseCore.Fractal(_key, x * Frequency, Layers, Lacunarity, Persistence);

	/// <summary>Fractal 1D noise in [-1, 1].</summary>
	/// <param name="x">The position.</param>
	public float Layered(float x) => (float)Layered((double)x);

	/// <summary>
	/// Fractal noise: <see cref="Layers" /> layers of 2D simplex noise, each finer and fainter than
	/// the last. The sum is divided by the total amplitude, so it stays in [-1, 1]. Each layer uses
	/// its own derived seed so the layers do not line up.
	/// </summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	public double Layered(double x, double y) =>
		NoiseCore.Fractal(_key, x * Frequency, y * Frequency, Layers, Lacunarity, Persistence);

	/// <summary>Fractal 2D noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	public float Layered(float x, float y) => (float)Layered((double)x, y);

	/// <summary>Fractal 3D noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="z">The z position.</param>
	public double Layered(double x, double y, double z) =>
		NoiseCore.Fractal(
			_key,
			x * Frequency,
			y * Frequency,
			z * Frequency,
			Layers,
			Lacunarity,
			Persistence
		);

	/// <summary>Fractal 3D noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="z">The z position.</param>
	public float Layered(float x, float y, float z) => (float)Layered((double)x, y, z);

	/// <summary>
	/// Ridged multifractal noise: sharp crests where the base noise crosses zero, good for mountain
	/// ranges. Each layer is <c>(1 - |n|)�</c>, weighted by how high the layer below reached so
	/// ridges pile up on ridges. The result is in [0, 1], with 1 on the crests.
	/// </summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	public double Ridged(double x, double y) =>
		NoiseCore.Ridged(_key, x * Frequency, y * Frequency, Layers, Lacunarity, Persistence);

	/// <summary>Ridged multifractal noise in [0, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	public float Ridged(float x, float y) => (float)Ridged((double)x, y);

	/// <summary>
	/// Turbulence: the layers' absolute values added up, which gives billowy clouds and creased
	/// flames. The result is in [0, 1].
	/// </summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	public double Turbulence(double x, double y) =>
		NoiseCore.Turbulence(_key, x * Frequency, y * Frequency, Layers, Lacunarity, Persistence);

	/// <summary>Turbulence in [0, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	public float Turbulence(float x, float y) => (float)Turbulence((double)x, y);

	/// <summary>
	/// Domain warp: moves the sample point by two more noise lookups (from derived seeds, shifting by
	/// up to <see cref="WarpStrength" />) before sampling, which bends straight features into swirls
	/// and rivers. The warp and the sample use <see cref="Layers" /> layers. The result is in [-1, 1].
	/// </summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	public double Warped(double x, double y)
	{
		double px = x * Frequency;
		double py = y * Frequency;
		double shift = WarpStrength * Frequency;
		double wx = NoiseCore.Fractal(_warpX, px, py, Layers, Lacunarity, Persistence);
		double wy = NoiseCore.Fractal(_warpY, px, py, Layers, Lacunarity, Persistence);

		return NoiseCore.Fractal(
			_key,
			px + (wx * shift),
			py + (wy * shift),
			Layers,
			Lacunarity,
			Persistence
		);
	}

	/// <summary>Domain-warped 2D noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	public float Warped(float x, float y) => (float)Warped((double)x, y);

	/// <summary>Domain-warped 3D noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="z">The z position.</param>
	public double Warped(double x, double y, double z)
	{
		double px = x * Frequency;
		double py = y * Frequency;
		double pz = z * Frequency;
		double shift = WarpStrength * Frequency;
		double wx = NoiseCore.Fractal(_warpX, px, py, pz, Layers, Lacunarity, Persistence);
		double wy = NoiseCore.Fractal(_warpY, px, py, pz, Layers, Lacunarity, Persistence);
		double wz = NoiseCore.Fractal(_warpZ, px, py, pz, Layers, Lacunarity, Persistence);

		return NoiseCore.Fractal(
			_key,
			px + (wx * shift),
			py + (wy * shift),
			pz + (wz * shift),
			Layers,
			Lacunarity,
			Persistence
		);
	}

	/// <summary>Domain-warped 3D noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="z">The z position.</param>
	public float Warped(float x, float y, float z) => (float)Warped((double)x, y, z);

	/// <summary>
	/// One-dimensional gradient noise that repeats exactly every <paramref name="period" />, for
	/// looping animation or a ring around a planet. The period holds <c>max(1, round(period * Frequency))</c>
	/// lattice cells, so the feature size is the nearest the loop can get to <see cref="Frequency" />.
	/// The result is in [-1, 1].
	/// </summary>
	/// <param name="t">The position.</param>
	/// <param name="period">The distance after which the noise repeats, greater than zero.</param>
	public double Loop(double t, double period)
	{
		ThrowIfBadSize(period, nameof(period));

		long cells = CellCount(period);

		return NoiseCore.LineLooped(_key, t / period * cells, cells);
	}

	/// <summary>Looping 1D noise in [-1, 1].</summary>
	/// <param name="t">The position.</param>
	/// <param name="period">The distance after which the noise repeats, greater than zero.</param>
	public float Loop(float t, float period) => (float)Loop((double)t, period);

	/// <summary>
	/// Two-dimensional noise that tiles seamlessly: the value at <c>x + width</c> or
	/// <c>y + height</c> equals the value at <c>x</c>, <c>y</c>. It uses Perlin gradient noise with
	/// wrapped lattice indices, because simplex noise does not tile on a rectangle. The width and
	/// height hold <c>max(1, round(size * Frequency))</c> cells each. The result is in [-1, 1].
	/// </summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="width">The tile width, greater than zero.</param>
	/// <param name="height">The tile height, greater than zero.</param>
	public double Tiled(double x, double y, double width, double height)
	{
		ThrowIfBadSize(width, nameof(width));
		ThrowIfBadSize(height, nameof(height));

		long cellsX = CellCount(width);
		long cellsY = CellCount(height);

		return NoiseCore.GradientLooped(
			_key,
			x / width * cellsX,
			y / height * cellsY,
			cellsX,
			cellsY
		);
	}

	/// <summary>Tiling 2D noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="width">The tile width, greater than zero.</param>
	/// <param name="height">The tile height, greater than zero.</param>
	public float Tiled(float x, float y, float width, float height) =>
		(float)Tiled((double)x, y, width, height);

	/// <summary>
	/// Fills a grid with 2D noise, row by row, with no allocation. Cell <c>(column, row)</c> holds
	/// <c>At(startX + column * step, startY + row * step)</c>, so the output matches single lookups
	/// exactly. This is the fast way to build a whole map chunk.
	/// </summary>
	/// <param name="output">Receives <c>width * height</c> values, row by row. It may be longer.</param>
	/// <param name="width">The number of columns.</param>
	/// <param name="height">The number of rows.</param>
	/// <param name="startX">The x position of the first column.</param>
	/// <param name="startY">The y position of the first row.</param>
	/// <param name="step">The distance between neighbouring cells.</param>
	public void Fill(
		Span<float> output,
		int width,
		int height,
		float startX,
		float startY,
		float step
	)
	{
		ThrowIfBadGrid(output, width, height);

		int index = 0;

		for (int row = 0; row < height; row++)
		{
			float y = startY + (row * step);
			double py = y * Frequency;

			for (int column = 0; column < width; column++)
			{
				float x = startX + (column * step);
				output[index++] = (float)NoiseCore.Simplex(_key, x * Frequency, py);
			}
		}
	}

	/// <summary>
	/// Fills a grid with fractal 2D noise, row by row, with no allocation. Cell <c>(column, row)</c>
	/// holds <c>Layered(startX + column * step, startY + row * step)</c>, using the
	/// <see cref="Layers" />, <see cref="Lacunarity" /> and <see cref="Persistence" /> settings.
	/// </summary>
	/// <param name="output">Receives <c>width * height</c> values, row by row. It may be longer.</param>
	/// <param name="width">The number of columns.</param>
	/// <param name="height">The number of rows.</param>
	/// <param name="startX">The x position of the first column.</param>
	/// <param name="startY">The y position of the first row.</param>
	/// <param name="step">The distance between neighbouring cells.</param>
	public void FillLayered(
		Span<float> output,
		int width,
		int height,
		float startX,
		float startY,
		float step
	)
	{
		ThrowIfBadGrid(output, width, height);

		int index = 0;

		for (int row = 0; row < height; row++)
		{
			float y = startY + (row * step);
			double py = y * Frequency;

			for (int column = 0; column < width; column++)
			{
				float x = startX + (column * step);
				output[index++] = (float)
					NoiseCore.Fractal(_key, x * Frequency, py, Layers, Lacunarity, Persistence);
			}
		}
	}

	private long CellCount(double size) => Math.Max(1L, (long)Math.Round(size * Frequency));

	private static void ThrowIfBadSetting(double value, string name)
	{
		if (!double.IsFinite(value) || value <= 0)
		{
			throw new ArgumentOutOfRangeException(
				name,
				value,
				"The value must be finite and greater than zero."
			);
		}
	}

	private static void ThrowIfBadSize(double size, string name)
	{
		if (!double.IsFinite(size) || size <= 0)
		{
			throw new ArgumentOutOfRangeException(
				name,
				size,
				"The size must be finite and greater than zero."
			);
		}
	}

	private static void ThrowIfBadGrid(Span<float> output, int width, int height)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(width);
		ArgumentOutOfRangeException.ThrowIfNegative(height);

		if (output.Length < (long)width * height)
		{
			throw new ArgumentException("The output is too short for the grid.", nameof(output));
		}
	}
}
