#:project ../../Auxil/Auxil.csproj
#:property TieredCompilation=false

using System.Diagnostics;
using Auxil.Maths;

const int BATCH = 2_000_000;

double sink = 0;

Console.WriteLine("ns per call, best of 5 batches after warm-up; the empty loop is subtracted");
Console.WriteLine($"{"function", -10} {"ExactMath", 10} {"Math", 10} {"ratio", 8}");
double baseline = Measure(x => x);
Compare("Exp", 1.0, 700.0, ExactMath.Exp, Math.Exp);
Compare("Exp2", 1.0, 1000.0, ExactMath.Exp2, double.Exp2);
Compare("Log", 0.001, 1000.0, ExactMath.Log, Math.Log);
Compare("Log2", 0.001, 1000.0, ExactMath.Log2, Math.Log2);
Compare("Sin", 0.0, 1000.0, ExactMath.Sin, Math.Sin);
Compare("Sin 1e10+", 1e10, 1e12, ExactMath.Sin, Math.Sin);
Compare("Sin 1e16+", 1e16, 1e18, ExactMath.Sin, Math.Sin);
Compare("Cos", 0.0, 1000.0, ExactMath.Cos, Math.Cos);
Compare("Tan", 0.0, 1000.0, ExactMath.Tan, Math.Tan);
Compare("Atan", 0.001, 100.0, ExactMath.Atan, Math.Atan);
Compare2("Atan2", ExactMath.Atan2, Math.Atan2);
Compare2("Pow", ExactMath.Pow, Math.Pow);
Console.WriteLine($"(sink {sink})");

void Compare(
	string name,
	double min,
	double max,
	Func<double, double> exact,
	Func<double, double> reference
)
{
	double ours = Measure(exact, min, max) - baseline;
	double theirs = Measure(reference, min, max) - baseline;
	Console.WriteLine($"{name, -10} {ours, 10:F1} {theirs, 10:F1} {ours / theirs, 7:F1}x");
}

void Compare2(
	string name,
	Func<double, double, double> exact,
	Func<double, double, double> reference
)
{
	double ours = Measure2(exact) - baseline;
	double theirs = Measure2(reference) - baseline;
	Console.WriteLine($"{name, -10} {ours, 10:F1} {theirs, 10:F1} {ours / theirs, 7:F1}x");
}

double Measure(Func<double, double> function, double min = 0.5, double max = 1.5)
{
	double step = (max - min) / BATCH;

	for (int i = 0; i < 3; i++)
	{
		sink += Run(function, min, step, BATCH / 4);
	}

	double best = double.MaxValue;

	for (int round = 0; round < 5; round++)
	{
		Stopwatch watch = Stopwatch.StartNew();
		sink += Run(function, min, step, BATCH);
		watch.Stop();
		best = Math.Min(best, watch.Elapsed.TotalMilliseconds * 1_000_000 / BATCH);
	}

	return best;
}

double Measure2(Func<double, double, double> function)
{
	double best = double.MaxValue;

	for (int round = 0; round < 6; round++)
	{
		Stopwatch watch = Stopwatch.StartNew();
		double sum = 0;
		double x = 0.5;

		for (int i = 0; i < BATCH; i++)
		{
			sum += function(x, 3.0 - x);
			x += 0.0000007;
		}

		watch.Stop();
		sink += sum;

		if (round > 0)
		{
			best = Math.Min(best, watch.Elapsed.TotalMilliseconds * 1_000_000 / BATCH);
		}
	}

	return best;
}

static double Run(Func<double, double> function, double start, double step, int count)
{
	double sum = 0;
	double x = start;

	for (int i = 0; i < count; i++)
	{
		sum += function(x);
		x += step;
	}

	return sum;
}
