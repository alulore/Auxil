#:project ../../Auxil/Auxil.csproj
#:property TieredCompilation=false

using System.Diagnostics;
using System.Numerics;
using Auxil.Procedural;
using Auxil.Randomness;

const int BATCH = 1_000_000;
const int GRID = 512;
const double STEP = 0.7310585786;

Noise noise = new(new Seed(2024), 0.05);
Noise single = new(new Seed(2024), 0.05) { Layers = 1, WarpStrength = 20 };
Cells cells = new(new Seed(2024), 8);
float[] grid = new float[GRID * GRID];
double sink = 0;

Console.WriteLine(
	"ns per sample, best of 5 batches after warm-up; targets: At 2D <= 20, At 3D <= 40, Cells <= 50"
);
Report("baseline: empty loop", n => Loop(n, (x, y, z) => x + y + z));
Report("At 1D double", n => Loop(n, (x, y, z) => noise.At(x)));
Report("At 1D float", n => Loop(n, (x, y, z) => noise.At((float)x)));
Report("At 2D double", n => Loop(n, (x, y, z) => noise.At(x, y)));
Report("At 2D float", n => Loop(n, (x, y, z) => noise.At((float)x, (float)y)));
Report("At 3D double", n => Loop(n, (x, y, z) => noise.At(x, y, z)));
Report("At 3D float", n => Loop(n, (x, y, z) => noise.At((float)x, (float)y, (float)z)));
Report("Layered 2D (4 layers)", n => Loop(n, (x, y, z) => noise.Layered(x, y)));
Report("Warped 2D (4 layers)", n => Loop(n, (x, y, z) => noise.Warped(x, y)));
Report("Warped 2D (1 layer)", n => Loop(n, (x, y, z) => single.Warped(x, y)));
Report("Loop (period 1000)", n => Loop(n, (x, y, z) => noise.Loop(x, 1000)));
Report("Tiled 2D (1000 x 1000)", n => Loop(n, (x, y, z) => noise.Tiled(x, y, 1000, 1000)));
Report("Cells.At", n => Loop(n, (x, y, z) => cells.At(x, y).Distance));
Report(
	"Fill 512x512 (per cell)",
	n =>
	{
		for (int i = 0; i < n; i++)
		{
			noise.Fill(grid, GRID, GRID, 0, 0, 1f);
		}

		return grid[0];
	},
	GRID * GRID,
	40
);
Report(
	"FillLayered 512x512, 4 layers (per cell)",
	n =>
	{
		for (int i = 0; i < n; i++)
		{
			noise.FillLayered(grid, GRID, GRID, 0, 0, 1f);
		}

		return grid[0];
	},
	GRID * GRID,
	10
);

IReadOnlyList<Vector2> points = Scatter.Points(new Seed(1).Dice(), 1000, 1000, 5);
Stopwatch scatter = Stopwatch.StartNew();
points = Scatter.Points(new Seed(2024).Dice(), 1000, 1000, 5);
scatter.Stop();
Console.WriteLine(
	$"{"Scatter.Points 1000x1000, minDistance 5", -42} {scatter.Elapsed.TotalMilliseconds, 8:F1} ms total, {points.Count / scatter.Elapsed.TotalSeconds, 10:F0} points/s ({points.Count} points)"
);
Console.WriteLine($"(sink {sink})");

static double Loop(int count, Func<double, double, double, double> sample)
{
	double sum = 0;
	double x = 0;
	double y = 100;
	double z = 200;

	for (int i = 0; i < count; i++)
	{
		sum += sample(x, y, z);
		x += STEP;
		y += STEP * 0.37;
		z -= STEP * 0.61;
	}

	return sum;
}

void Report(string name, Func<int, double> run, int perCall = 1, int calls = BATCH)
{
	for (int i = 0; i < 3; i++)
	{
		sink += run(Math.Max(1, calls / 4));
	}

	double best = double.MaxValue;

	for (int round = 0; round < 5; round++)
	{
		Stopwatch watch = Stopwatch.StartNew();
		sink += run(calls);
		watch.Stop();
		best = Math.Min(
			best,
			watch.Elapsed.TotalMilliseconds * 1_000_000 / ((double)calls * perCall)
		);
	}

	Console.WriteLine($"{name, -42} {best, 8:F1} ns");
}
