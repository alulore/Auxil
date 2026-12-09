#:project ../../Auxil/Auxil.csproj
#:property TieredCompilation=false

using System.Diagnostics;
using Auxil.Pathfinding;
using Auxil.Randomness;

const int SIZE = 256;
const int QUERIES = 1000;
const int REPEATS = 3;

Console.WriteLine(
	$"{SIZE}x{SIZE}, {QUERIES} random reachable queries per algorithm, best of {REPEATS} passes, Release"
);
Console.WriteLine(
	"us/query = wall time per query; KB/query = managed allocation per query (route array included)"
);
Console.WriteLine();

foreach (
	(string name, double density) in new[]
	{
		("random 25% walls", 0.25),
		("open map", 0.0),
		("random 40% walls", 0.40),
	}
)
{
	RunScenario(name, density);
}

RunMaze();
return;

static void RunScenario(string name, double density)
{
	Dice dice = new Seed(20261209).At(name).Dice();
	PathMap map = new(SIZE, SIZE);
	for (int y = 0; y < SIZE; y++)
	{
		for (int x = 0; x < SIZE; x++)
		{
			map.SetBlocked(x, y, dice.Chance(density));
		}
	}

	Report(name, map, dice);
}

static void RunMaze()
{
	Dice dice = new Seed(20261209).At("maze").Dice();
	PathMap map = new(SIZE - 1, SIZE - 1);
	for (int y = 0; y < SIZE - 1; y++)
	{
		for (int x = 0; x < SIZE - 1; x++)
		{
			map.SetBlocked(x, y, true);
		}
	}

	Stack<(int X, int Y)> trail = new();
	trail.Push((1, 1));
	map.SetBlocked(1, 1, false);
	(int X, int Y)[] steps = [(2, 0), (-2, 0), (0, 2), (0, -2)];
	while (trail.Count > 0)
	{
		(int x, int y) = trail.Peek();
		(int X, int Y)[] options = steps
			.Where(s =>
				x + s.X > 0
				&& y + s.Y > 0
				&& x + s.X < SIZE - 2
				&& y + s.Y < SIZE - 2
				&& map.IsBlocked(x + s.X, y + s.Y)
			)
			.ToArray();
		if (options.Length == 0)
		{
			trail.Pop();
			continue;
		}

		(int dx, int dy) = dice.Pick(options);
		map.SetBlocked(x + dx / 2, y + dy / 2, false);
		map.SetBlocked(x + dx, y + dy, false);
		trail.Push((x + dx, y + dy));
	}

	Report("maze (perfect, long winding routes)", map, dice);
}

static void Report(string name, PathMap map, Dice dice)
{
	Console.WriteLine($"== {name}");
	PathPoint[] open = Enumerable
		.Range(0, map.Width * map.Height)
		.Select(i => new PathPoint(i % map.Width, i / map.Width))
		.Where(p => !map.IsBlocked(p))
		.ToArray();
	using Pathfinder reference = new(map);
	reference.Options.Smooth = false;
	List<(PathPoint Start, PathPoint Goal, int Cost)> queries = [];
	while (queries.Count < QUERIES)
	{
		PathPoint start = dice.Pick(open);
		PathPoint goal = dice.Pick(open);
		PathResult result = reference.FindPath(start, goal);
		if (start != goal && result.Found)
		{
			queries.Add((start, goal, result.Cost));
		}
	}

	Console.WriteLine(
		$"{"algorithm", -22}{"build ms", 10}{"us/query", 11}{"KB/query", 10}{"nodes/query", 13}{"avg cost ratio", 16}{"wrong", 7}"
	);
	foreach (PathfinderAlgorithm algorithm in Enum.GetValues<PathfinderAlgorithm>())
	{
		foreach (bool smooth in new[] { false, true })
		{
			Measure(map, algorithm, smooth, queries);
		}
	}

	MeasureNearest(map, open, dice);
	MeasureCrowd(map, queries);
	Console.WriteLine();
}

static void Measure(
	PathMap map,
	PathfinderAlgorithm algorithm,
	bool smooth,
	List<(PathPoint Start, PathPoint Goal, int Cost)> queries
)
{
	Stopwatch build = Stopwatch.StartNew();
	using Pathfinder finder = new(map, algorithm);
	build.Stop();
	finder.Options.Smooth = smooth;
	foreach ((PathPoint start, PathPoint goal, int _) in queries.Take(200))
	{
		finder.FindPath(start, goal);
	}

	double best = double.MaxValue;
	long allocated = 0;
	long nodes = 0;
	int wrong = 0;
	double ratio = 0;
	for (int pass = 0; pass < REPEATS; pass++)
	{
		long before = GC.GetAllocatedBytesForCurrentThread();
		long passNodes = 0;
		int passWrong = 0;
		double passRatio = 0;
		Stopwatch watch = Stopwatch.StartNew();
		foreach ((PathPoint start, PathPoint goal, int cost) in queries)
		{
			PathResult result = finder.FindPath(start, goal);
			passNodes += result.NodesExpanded;
			passWrong += !result.Found || result.Cost < cost ? 1 : 0;
			passRatio += result.Found ? (double)result.Cost / cost : 0;
		}

		watch.Stop();
		double micros = watch.Elapsed.TotalMilliseconds * 1000 / queries.Count;
		if (micros < best)
		{
			best = micros;
			allocated = GC.GetAllocatedBytesForCurrentThread() - before;
			nodes = passNodes;
			wrong = passWrong;
			ratio = passRatio / queries.Count;
		}
	}

	string label = algorithm + (smooth ? " +smooth" : "");
	Console.WriteLine(
		$"{label, -22}{build.Elapsed.TotalMilliseconds, 10:F1}{best, 11:F1}{allocated / 1024.0 / queries.Count, 10:F2}{nodes / (double)queries.Count, 13:F0}{ratio, 16:F4}{wrong, 7}"
	);
}

static void MeasureNearest(PathMap map, PathPoint[] open, Dice dice)
{
	using Pathfinder finder = new(map);
	finder.Options.Smooth = false;
	List<(PathPoint Start, PathPoint[] Goals)> queries = Enumerable
		.Range(0, QUERIES)
		.Select(_ =>
			(dice.Pick(open), Enumerable.Range(0, 5).Select(_ => dice.Pick(open)).ToArray())
		)
		.ToList();
	foreach ((PathPoint start, PathPoint[] goals) in queries.Take(100))
	{
		finder.TryFindPathToNearest(start, goals, out PathResult _);
	}

	long before = GC.GetAllocatedBytesForCurrentThread();
	Stopwatch watch = Stopwatch.StartNew();
	foreach ((PathPoint start, PathPoint[] goals) in queries)
	{
		finder.TryFindPathToNearest(start, goals, out PathResult _);
	}

	watch.Stop();
	long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
	Console.WriteLine(
		$"{"nearest of 5 goals", -22}{"", 10}{watch.Elapsed.TotalMilliseconds * 1000 / QUERIES, 11:F1}{allocated / 1024.0 / QUERIES, 10:F2}"
	);
}

static void MeasureCrowd(PathMap map, List<(PathPoint Start, PathPoint Goal, int Cost)> queries)
{
	using CrowdField field = new(map);
	field.SetGoal(queries[0].Goal);
	Stopwatch setGoal = Stopwatch.StartNew();
	for (int i = 0; i < 50; i++)
	{
		field.SetGoal(queries[i].Goal);
	}

	setGoal.Stop();
	long before = GC.GetAllocatedBytesForCurrentThread();
	Stopwatch watch = Stopwatch.StartNew();
	int steps = 0;
	for (int i = 0; i < QUERIES; i++)
	{
		if (field.TryGetNextStep(queries[i].Start, out PathPoint _))
		{
			steps++;
		}
	}

	watch.Stop();
	long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
	Console.WriteLine(
		$"{"CrowdField.SetGoal", -22}{"", 10}{setGoal.Elapsed.TotalMilliseconds * 1000 / 50, 11:F1}   (one flow field for the whole map)"
	);
	Console.WriteLine(
		$"{"CrowdField next step", -22}{"", 10}{watch.Elapsed.TotalMilliseconds * 1000 / QUERIES, 11:F2}{allocated / 1024.0 / QUERIES, 10:F2}   ({steps} of {QUERIES} had a step)"
	);
}
