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
	private const double DEFAULT_LACUNARITY = 2.0;
	private const double DEFAULT_PERSISTENCE = 0.5;

	private readonly ulong _key;
	private readonly ulong _warpX;
	private readonly ulong _warpY;
	private readonly ulong _warpZ;

	/// <summary>Creates noise for a seed.</summary>
	/// <param name="seed">The seed that decides every value.</param>
	/// <param name="frequency">How many noise features fit in one unit. Higher is busier.</param>
	public Noise(Seed seed, double frequency = 1)
	{
		if (!double.IsFinite(frequency) || frequency <= 0)
		{
			throw new ArgumentOutOfRangeException(
				nameof(frequency),
				frequency,
				"The frequency must be finite and greater than zero."
			);
		}

		Seed = seed;
		Frequency = frequency;
		_key = Mix.Combine(seed.Value, NOISE_SALT);
		_warpX = Mix.Combine(_key, WARP_X);
		_warpY = Mix.Combine(_key, WARP_Y);
		_warpZ = Mix.Combine(_key, WARP_Z);
	}

	/// <summary>The seed that decides every value.</summary>
	public Seed Seed { get; }

	/// <summary>How many noise features fit in one unit.</summary>
	public double Frequency { get; }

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
	/// Fractal noise: several layers of 1D noise, each finer and fainter than the last, so a hill has
	/// bumps and the bumps have grit. The sum is divided by the total amplitude, so it stays in [-1, 1].
	/// </summary>
	/// <param name="x">The position.</param>
	/// <param name="layers">How many layers to add, at least 1. One layer equals <see cref="At(double)" />.</param>
	/// <param name="lacunarity">How much finer each layer is.</param>
	/// <param name="persistence">How much of the amplitude each layer keeps.</param>
	public double Layered(
		double x,
		int layers = 4,
		double lacunarity = DEFAULT_LACUNARITY,
		double persistence = DEFAULT_PERSISTENCE
	)
	{
		ThrowIfNoLayers(layers);

		return NoiseCore.Fractal(_key, x * Frequency, layers, lacunarity, persistence);
	}

	/// <summary>Fractal 1D noise in [-1, 1].</summary>
	/// <param name="x">The position.</param>
	/// <param name="layers">How many layers to add, at least 1.</param>
	/// <param name="lacunarity">How much finer each layer is.</param>
	/// <param name="persistence">How much of the amplitude each layer keeps.</param>
	public float Layered(
		float x,
		int layers = 4,
		float lacunarity = 2f,
		float persistence = 0.5f
	) => (float)Layered((double)x, layers, lacunarity, persistence);

	/// <summary>
	/// Fractal noise: several layers of 2D simplex noise, each finer and fainter than the last. The
	/// sum is divided by the total amplitude, so it stays in [-1, 1]. Each layer uses its own derived
	/// seed so the layers do not line up.
	/// </summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="layers">How many layers to add, at least 1. One layer equals <see cref="At(double, double)" />.</param>
	/// <param name="lacunarity">How much finer each layer is.</param>
	/// <param name="persistence">How much of the amplitude each layer keeps.</param>
	public double Layered(
		double x,
		double y,
		int layers = 4,
		double lacunarity = DEFAULT_LACUNARITY,
		double persistence = DEFAULT_PERSISTENCE
	)
	{
		ThrowIfNoLayers(layers);

		return NoiseCore.Fractal(
			_key,
			x * Frequency,
			y * Frequency,
			layers,
			lacunarity,
			persistence
		);
	}

	/// <summary>Fractal 2D noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="layers">How many layers to add, at least 1.</param>
	/// <param name="lacunarity">How much finer each layer is.</param>
	/// <param name="persistence">How much of the amplitude each layer keeps.</param>
	public float Layered(
		float x,
		float y,
		int layers = 4,
		float lacunarity = 2f,
		float persistence = 0.5f
	) => (float)Layered((double)x, y, layers, lacunarity, persistence);

	/// <summary>Fractal 3D noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="z">The z position.</param>
	/// <param name="layers">How many layers to add, at least 1.</param>
	/// <param name="lacunarity">How much finer each layer is.</param>
	/// <param name="persistence">How much of the amplitude each layer keeps.</param>
	public double Layered(
		double x,
		double y,
		double z,
		int layers = 4,
		double lacunarity = DEFAULT_LACUNARITY,
		double persistence = DEFAULT_PERSISTENCE
	)
	{
		ThrowIfNoLayers(layers);

		return NoiseCore.Fractal(
			_key,
			x * Frequency,
			y * Frequency,
			z * Frequency,
			layers,
			lacunarity,
			persistence
		);
	}

	/// <summary>Fractal 3D noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="z">The z position.</param>
	/// <param name="layers">How many layers to add, at least 1.</param>
	/// <param name="lacunarity">How much finer each layer is.</param>
	/// <param name="persistence">How much of the amplitude each layer keeps.</param>
	public float Layered(
		float x,
		float y,
		float z,
		int layers = 4,
		float lacunarity = 2f,
		float persistence = 0.5f
	) => (float)Layered((double)x, y, z, layers, lacunarity, persistence);

	/// <summary>
	/// Ridged multifractal noise: sharp crests where the base noise crosses zero, good for mountain
	/// ranges. Each layer is <c>(1 - |n|)²</c>, weighted by how high the layer below reached so
	/// ridges pile up on ridges. The result is in [0, 1], with 1 on the crests.
	/// </summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="layers">How many layers to add, at least 1.</param>
	/// <param name="lacunarity">How much finer each layer is.</param>
	/// <param name="persistence">How much of the amplitude each layer keeps.</param>
	public double Ridged(
		double x,
		double y,
		int layers = 4,
		double lacunarity = DEFAULT_LACUNARITY,
		double persistence = DEFAULT_PERSISTENCE
	)
	{
		ThrowIfNoLayers(layers);

		return NoiseCore.Ridged(
			_key,
			x * Frequency,
			y * Frequency,
			layers,
			lacunarity,
			persistence
		);
	}

	/// <summary>Ridged multifractal noise in [0, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="layers">How many layers to add, at least 1.</param>
	/// <param name="lacunarity">How much finer each layer is.</param>
	/// <param name="persistence">How much of the amplitude each layer keeps.</param>
	public float Ridged(
		float x,
		float y,
		int layers = 4,
		float lacunarity = 2f,
		float persistence = 0.5f
	) => (float)Ridged((double)x, y, layers, lacunarity, persistence);

	/// <summary>
	/// Turbulence: the layers' absolute values added up, which gives billowy clouds and creased
	/// flames. The result is in [0, 1].
	/// </summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="layers">How many layers to add, at least 1.</param>
	/// <param name="lacunarity">How much finer each layer is.</param>
	/// <param name="persistence">How much of the amplitude each layer keeps.</param>
	public double Turbulence(
		double x,
		double y,
		int layers = 4,
		double lacunarity = DEFAULT_LACUNARITY,
		double persistence = DEFAULT_PERSISTENCE
	)
	{
		ThrowIfNoLayers(layers);

		return NoiseCore.Turbulence(
			_key,
			x * Frequency,
			y * Frequency,
			layers,
			lacunarity,
			persistence
		);
	}

	/// <summary>Turbulence in [0, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="layers">How many layers to add, at least 1.</param>
	/// <param name="lacunarity">How much finer each layer is.</param>
	/// <param name="persistence">How much of the amplitude each layer keeps.</param>
	public float Turbulence(
		float x,
		float y,
		int layers = 4,
		float lacunarity = 2f,
		float persistence = 0.5f
	) => (float)Turbulence((double)x, y, layers, lacunarity, persistence);

	/// <summary>
	/// Domain warp: moves the sample point by two more noise lookups (from derived seeds) before
	/// sampling, which bends straight features into swirls and rivers. The result is in [-1, 1].
	/// </summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="strength">The largest shift, in the same units as the position. Zero gives no warp.</param>
	/// <param name="layers">How many fractal layers the warp and the sample use, at least 1.</param>
	public double Warped(double x, double y, double strength, int layers = 1)
	{
		ThrowIfNoLayers(layers);

		double px = x * Frequency;
		double py = y * Frequency;
		double shift = strength * Frequency;
		double wx = NoiseCore.Fractal(
			_warpX,
			px,
			py,
			layers,
			DEFAULT_LACUNARITY,
			DEFAULT_PERSISTENCE
		);
		double wy = NoiseCore.Fractal(
			_warpY,
			px,
			py,
			layers,
			DEFAULT_LACUNARITY,
			DEFAULT_PERSISTENCE
		);

		return NoiseCore.Fractal(
			_key,
			px + (wx * shift),
			py + (wy * shift),
			layers,
			DEFAULT_LACUNARITY,
			DEFAULT_PERSISTENCE
		);
	}

	/// <summary>Domain-warped 2D noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="strength">The largest shift, in the same units as the position.</param>
	/// <param name="layers">How many fractal layers the warp and the sample use, at least 1.</param>
	public float Warped(float x, float y, float strength, int layers = 1) =>
		(float)Warped((double)x, y, strength, layers);

	/// <summary>Domain-warped 3D noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="z">The z position.</param>
	/// <param name="strength">The largest shift, in the same units as the position.</param>
	/// <param name="layers">How many fractal layers the warp and the sample use, at least 1.</param>
	public double Warped(double x, double y, double z, double strength, int layers = 1)
	{
		ThrowIfNoLayers(layers);

		double px = x * Frequency;
		double py = y * Frequency;
		double pz = z * Frequency;
		double shift = strength * Frequency;
		double wx = NoiseCore.Fractal(
			_warpX,
			px,
			py,
			pz,
			layers,
			DEFAULT_LACUNARITY,
			DEFAULT_PERSISTENCE
		);
		double wy = NoiseCore.Fractal(
			_warpY,
			px,
			py,
			pz,
			layers,
			DEFAULT_LACUNARITY,
			DEFAULT_PERSISTENCE
		);
		double wz = NoiseCore.Fractal(
			_warpZ,
			px,
			py,
			pz,
			layers,
			DEFAULT_LACUNARITY,
			DEFAULT_PERSISTENCE
		);

		return NoiseCore.Fractal(
			_key,
			px + (wx * shift),
			py + (wy * shift),
			pz + (wz * shift),
			layers,
			DEFAULT_LACUNARITY,
			DEFAULT_PERSISTENCE
		);
	}

	/// <summary>Domain-warped 3D noise in [-1, 1].</summary>
	/// <param name="x">The x position.</param>
	/// <param name="y">The y position.</param>
	/// <param name="z">The z position.</param>
	/// <param name="strength">The largest shift, in the same units as the position.</param>
	/// <param name="layers">How many fractal layers the warp and the sample use, at least 1.</param>
	public float Warped(float x, float y, float z, float strength, int layers = 1) =>
		(float)Warped((double)x, y, z, strength, layers);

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
	/// holds <c>Layered(startX + column * step, startY + row * step, layers)</c>.
	/// </summary>
	/// <param name="output">Receives <c>width * height</c> values, row by row. It may be longer.</param>
	/// <param name="width">The number of columns.</param>
	/// <param name="height">The number of rows.</param>
	/// <param name="startX">The x position of the first column.</param>
	/// <param name="startY">The y position of the first row.</param>
	/// <param name="step">The distance between neighbouring cells.</param>
	/// <param name="layers">How many layers to add, at least 1. Each is twice as fine and half as strong as the last.</param>
	public void FillLayered(
		Span<float> output,
		int width,
		int height,
		float startX,
		float startY,
		float step,
		int layers = 4
	)
	{
		ThrowIfBadGrid(output, width, height);
		ThrowIfNoLayers(layers);

		int index = 0;

		for (int row = 0; row < height; row++)
		{
			float y = startY + (row * step);
			double py = y * Frequency;

			for (int column = 0; column < width; column++)
			{
				float x = startX + (column * step);
				output[index++] = (float)
					NoiseCore.Fractal(
						_key,
						x * Frequency,
						py,
						layers,
						DEFAULT_LACUNARITY,
						DEFAULT_PERSISTENCE
					);
			}
		}
	}

	private long CellCount(double size) => Math.Max(1L, (long)Math.Round(size * Frequency));

	private static void ThrowIfNoLayers(int layers)
	{
		if (layers < 1)
		{
			throw new ArgumentOutOfRangeException(
				nameof(layers),
				layers,
				"At least one layer is needed."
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
