#:project ../../Auxil/Auxil.csproj

using System.Diagnostics;
using System.Globalization;
using Auxil.Randomness;

List<CheckResult> results = [];
Stopwatch total = Stopwatch.StartNew();

foreach ((string name, Func<CheckResult> run) in Checks.All)
{
	Stopwatch watch = Stopwatch.StartNew();
	CheckResult result = run();
	results.Add(result);
	Console.WriteLine(
		$"{(result.Pass ? "PASS" : "FAIL")} {name, -34} {result.Detail} [{watch.ElapsedMilliseconds} ms]"
	);
}

Checks.Speed();

int failures = results.Count(r => !r.Pass);
Console.WriteLine();
Console.WriteLine(
	$"{results.Count - failures}/{results.Count} checks passed in {total.Elapsed.TotalSeconds:F1} s"
);

return failures > 0 ? 1 : 0;

internal readonly record struct CheckResult(bool Pass, string Detail);

internal static class Checks
{
	private const double P_LOW = 0.0001;
	private const double P_HIGH = 0.9999;
	private const double MAX_CORRELATION = 0.005;
	private const int BUCKETS = 1000;
	private const ulong GAMMA = 0x9E3779B97F4A7C15;

	internal static readonly (string Name, Func<CheckResult> Run)[] All =
	[
		("01 bit frequency", BitFrequency),
		("02 byte uniformity", ByteUniformity),
		("03 double/float uniformity", DoubleFloatUniformity),
		("04 serial correlation", SerialCorrelation),
		("05 runs up/down", RunsTest),
		("06 sequential seeds", SequentialSeeds),
		("07 keyed siblings", KeyedSiblings),
		("08 avalanche", Avalanche),
		("09 hash collisions", Collisions),
		("10 range bias", RangeBias),
		("11 bell", Bell),
		("12 shuffle uniformity", ShuffleUniformity),
		("13 pick and weighted", PickAndWeighted),
		("14 save/load", SaveLoad),
		("15 stream independence", StreamIndependence),
	];

	private static ulong NextUnsigned(Random random) =>
		unchecked((ulong)random.NextInt64()) ^ (unchecked((ulong)random.NextInt64()) << 32);

	private static CheckResult Result(bool pass, string detail) => new(pass, detail);

	private static string F(double value) => value.ToString("G5", CultureInfo.InvariantCulture);

	private static bool PInRange(double p) => p is >= P_LOW and <= P_HIGH;

	private static CheckResult BitFrequency()
	{
		const int N = 1_000_000;
		Dice dice = new Seed(1001).Dice();
		long[] ones = new long[64];

		for (int i = 0; i < N; i++)
		{
			ulong bits = dice.Bits();

			for (int b = 0; b < 64; b++)
			{
				ones[b] += (long)((bits >> b) & 1);
			}
		}

		double maxZ = ones.Max(c => Math.Abs((c - (N / 2.0)) / Math.Sqrt(N / 4.0)));

		return Result(maxZ < 4.5, $"64 bits over {N:N0} draws, max |z| = {F(maxZ)} (limit 4.5)");
	}

	private static CheckResult ByteUniformity()
	{
		const int WORDS = 500_000;
		Dice dice = new Seed(1002).Dice();
		long[] counts = new long[256];

		for (int i = 0; i < WORDS; i++)
		{
			ulong bits = dice.Bits();

			for (int b = 0; b < 8; b++)
			{
				counts[(bits >> (b * 8)) & 0xFF]++;
			}
		}

		(double stat, double p) = Stats.ChiSquareUniform(counts);

		return Result(PInRange(p), $"{WORDS * 8:N0} bytes, chi2 = {F(stat)} df 255, p = {F(p)}");
	}

	private static CheckResult DoubleFloatUniformity()
	{
		const int N = 10_000_000;
		Dice dice = new Seed(1003).Dice();
		long[] doubles = new long[BUCKETS];
		long[] floats = new long[BUCKETS];
		double minD = 1;
		double maxD = 0;
		double minF = 1;
		double maxF = 0;

		for (int i = 0; i < N; i++)
		{
			double d = dice.Double();
			doubles[(int)(d * BUCKETS)]++;
			minD = Math.Min(minD, d);
			maxD = Math.Max(maxD, d);
		}

		for (int i = 0; i < N; i++)
		{
			float f = dice.Float();
			floats[(int)((double)f * BUCKETS)]++;
			minF = Math.Min(minF, f);
			maxF = Math.Max(maxF, f);
		}

		(double statD, double pD) = Stats.ChiSquareUniform(doubles);
		(double statF, double pF) = Stats.ChiSquareUniform(floats);
		bool inRange = minD >= 0 && maxD < 1 && minF >= 0 && maxF < 1;

		return Result(
			PInRange(pD) && PInRange(pF) && inRange,
			$"double chi2 {F(statD)} p {F(pD)}, float chi2 {F(statF)} p {F(pF)} (df 999); double [{F(minD)}, {F(maxD)}], float [{F(minF)}, {F(maxF)}]"
		);
	}

	private static double[] Doubles(Dice dice, int count)
	{
		double[] values = new double[count];

		for (int i = 0; i < count; i++)
		{
			values[i] = dice.Double();
		}

		return values;
	}

	private static CheckResult SerialCorrelation()
	{
		double[] x = Doubles(new Seed(1004).Dice(), 1_000_000);
		double lag1 = Stats.Correlation(x.AsSpan(0, x.Length - 1), x.AsSpan(1));
		double lag2 = Stats.Correlation(x.AsSpan(0, x.Length - 2), x.AsSpan(2));

		return Result(
			Math.Abs(lag1) < MAX_CORRELATION && Math.Abs(lag2) < MAX_CORRELATION,
			$"1M doubles, lag-1 r = {F(lag1)}, lag-2 r = {F(lag2)} (limit {MAX_CORRELATION})"
		);
	}

	private static CheckResult RunsTest()
	{
		double[] x = Doubles(new Seed(1005).Dice(), 1_000_000);
		int n = x.Length;
		int runs = 1;

		for (int i = 2; i < n; i++)
		{
			if ((x[i] > x[i - 1]) != (x[i - 1] > x[i - 2]))
			{
				runs++;
			}
		}

		double mean = ((2.0 * n) - 1) / 3;
		double variance = ((16.0 * n) - 29) / 90;
		double z = (runs - mean) / Math.Sqrt(variance);

		return Result(
			Math.Abs(z) < 4,
			$"runs up/down {runs}, expected {F(mean)} +- {F(Math.Sqrt(variance))}, z = {F(z)} (limit 4)"
		);
	}

	private static CheckResult SequentialSeeds()
	{
		const int N = 1_000_000;
		double[] values = new double[N];
		long[] counts = new long[BUCKETS];

		for (int i = 0; i < N; i++)
		{
			values[i] = new Seed((ulong)i).Double();
			counts[(int)(values[i] * BUCKETS)]++;
		}

		(double stat, double p) = Stats.ChiSquareUniform(counts);
		double r = Stats.Correlation(values.AsSpan(0, N - 1), values.AsSpan(1));

		return Result(
			PInRange(p) && Math.Abs(r) < MAX_CORRELATION,
			$"Seed(0..{N - 1}).Double(): chi2 {F(stat)} p {F(p)}, consecutive r = {F(r)}"
		);
	}

	private static CheckResult KeyedSiblings()
	{
		const int N = 1_000_000;
		const int SIDE = 1000;
		Seed world = Seed.From("world");
		double[] numeric = new double[N];
		double[] text = new double[N];
		double[] grid = new double[N];

		for (int i = 0; i < N; i++)
		{
			numeric[i] = world.At("villager", i).Double();
			text[i] = world.At($"v{i}").Double();
		}

		for (int i = 0; i < SIDE; i++)
		{
			for (int j = 0; j < SIDE; j++)
			{
				grid[(i * SIDE) + j] = world.At(i, j).Double();
			}
		}

		(double sNum, double pNum) = Stats.ChiSquareUniform(Stats.Bucket(numeric));
		(double sText, double pText) = Stats.ChiSquareUniform(Stats.Bucket(text));
		(double sGrid, double pGrid) = Stats.ChiSquareUniform(Stats.Bucket(grid));
		double rNum = Stats.Correlation(numeric.AsSpan(0, N - 1), numeric.AsSpan(1));
		double rText = Stats.Correlation(text.AsSpan(0, N - 1), text.AsSpan(1));
		double rRow = Stats.Correlation(grid.AsSpan(0, N - 1), grid.AsSpan(1));
		double rColumn = Stats.Correlation(grid.AsSpan(0, N - SIDE), grid.AsSpan(SIDE));

		bool pass =
			PInRange(pNum)
			&& PInRange(pText)
			&& PInRange(pGrid)
			&& new[] { rNum, rText, rRow, rColumn }.All(r => Math.Abs(r) < MAX_CORRELATION);

		return Result(
			pass,
			$"At(\"villager\",i) p {F(pNum)} r {F(rNum)}; At($\"v{{i}}\") p {F(pText)} r {F(rText)}; At(i,j) 1000x1000 p {F(pGrid)}, x-neighbour r {F(rRow)}, y-neighbour r {F(rColumn)}"
		);
	}

	private sealed class FlipTally
	{
		internal long[] OutputFlips { get; } = new long[64];

		internal long Trials { get; private set; }

		internal long TotalFlipped { get; private set; }

		internal void Add(ulong difference)
		{
			Trials++;
			TotalFlipped += (long)ulong.PopCount(difference);

			for (int b = 0; b < 64; b++)
			{
				OutputFlips[b] += (long)((difference >> b) & 1);
			}
		}

		internal double Average => (double)TotalFlipped / Trials;

		internal double MinBit => OutputFlips.Min() / (double)Trials;

		internal double MaxBit => OutputFlips.Max() / (double)Trials;

		internal bool Pass => Average is >= 31.5 and <= 32.5 && MinBit >= 0.45 && MaxBit <= 0.55;

		internal string Describe(string label) =>
			$"{label} avg {F(Average)} bits, per-bit [{F(MinBit * 100)}%, {F(MaxBit * 100)}%]";
	}

	private static FlipTally FlipU64(int samples, int seed, Func<ulong, ulong, ulong> function)
	{
		Random random = new(seed);
		FlipTally tally = new();

		for (int s = 0; s < samples; s++)
		{
			ulong x = NextUnsigned(random);
			ulong context = NextUnsigned(random);
			ulong baseline = function(x, context);

			for (int b = 0; b < 64; b++)
			{
				tally.Add(baseline ^ function(x ^ (1UL << b), context));
			}
		}

		return tally;
	}

	private static FlipTally FlipText(int samples, int seed)
	{
		const int LENGTH = 12;
		Random random = new(seed);
		FlipTally tally = new();

		for (int s = 0; s < samples; s++)
		{
			char[] chars = new char[LENGTH];

			for (int i = 0; i < LENGTH; i++)
			{
				chars[i] = (char)random.Next('a', 'z' + 1);
			}

			ulong baseline = Seed.From(new string(chars)).Value;

			for (int p = 0; p < LENGTH; p++)
			{
				for (int b = 0; b < 16; b++)
				{
					char[] flipped = [.. chars];
					flipped[p] = (char)(flipped[p] ^ (1 << b));
					tally.Add(baseline ^ Seed.From(new string(flipped)).Value);
				}
			}
		}

		return tally;
	}

	private static CheckResult Avalanche()
	{
		FlipTally draw = FlipU64(2000, 1, (x, _) => new Seed(x).Dice().Bits());
		FlipTally combineSeed = FlipU64(2000, 2, (x, part) =>
			new Seed(x).At(SeedPart.FromBits(part)).Value
		);
		FlipTally combinePart = FlipU64(2000, 3, (part, x) =>
			new Seed(x).At(SeedPart.FromBits(part)).Value
		);
		FlipTally text = FlipText(3000, 4);

		return Result(
			draw.Pass && combineSeed.Pass && combinePart.Pass && text.Pass,
			$"{draw.Describe("Draw(seed)")}; {combineSeed.Describe("Combine(seed)")}; {combinePart.Describe("Combine(part)")}; {text.Describe("HashText(char)")}"
		);
	}

	private static CheckResult Collisions()
	{
		const int HALF = 1_000_000;
		Random random = new(9);
		HashSet<string> words = new(HALF, StringComparer.Ordinal);

		while (words.Count < HALF)
		{
			char[] chars = new char[random.Next(5, 13)];

			for (int i = 0; i < chars.Length; i++)
			{
				chars[i] = (char)random.Next('a', 'z' + 1);
			}

			words.Add(new string(chars));
		}

		HashSet<ulong> hashes = new(2 * HALF);
		int textCollisions = 0;

		for (int i = 0; i < HALF; i++)
		{
			textCollisions += hashes.Add(Seed.From($"npc{i}").Value) ? 0 : 1;
		}

		foreach (string word in words)
		{
			textCollisions += hashes.Add(Seed.From(word).Value) ? 0 : 1;
		}

		Seed world = Seed.From("world");
		HashSet<ulong> pairs = new(2 * HALF);
		int pairCollisions = 0;

		for (int a = 0; a < 2000; a++)
		{
			for (int b = 0; b < 1000; b++)
			{
				pairCollisions += pairs.Add(world.At(a, b).Value) ? 0 : 1;
			}
		}

		return Result(
			textCollisions == 0 && pairCollisions == 0,
			$"{2 * HALF:N0} text hashes: {textCollisions} collisions; {2 * HALF:N0} At(a,b) pairs: {pairCollisions} collisions"
		);
	}

	private static CheckResult RangeBias()
	{
		int[] sizes = [2, 3, 6, 7, 10, 100, 1000];
		Dice dice = new Seed(1010).Dice();
		List<string> parts = [];
		bool pass = true;

		foreach (int size in sizes)
		{
			int draws = Math.Max(1_000_000, size * 2000);
			long[] counts = new long[size];
			int outside = 0;

			for (int i = 0; i < draws; i++)
			{
				int value = dice.Range(0, size);

				if (value < 0 || value >= size)
				{
					outside++;
				}
				else
				{
					counts[value]++;
				}
			}

			(_, double p) = Stats.ChiSquareUniform(counts);
			pass &= PInRange(p) && outside == 0;
			parts.Add($"{size}:p={F(p)}");
		}

		const long HUGE = (long)(3UL << 61);
		const int N = 1_000_000;
		long[] thirds = new long[3];
		double sum = 0;
		int outsideHuge = 0;

		for (int i = 0; i < N; i++)
		{
			long value = dice.Range(0L, HUGE);
			outsideHuge += value < 0 || value >= HUGE ? 1 : 0;
			thirds[Math.Clamp((int)(value / (HUGE / 3)), 0, 2)]++;
			sum += (double)value / HUGE;
		}

		double meanFraction = sum / N;
		(_, double pThirds) = Stats.ChiSquareUniform(thirds);
		pass &= outsideHuge == 0 && Math.Abs(meanFraction - 0.5) < 0.0015 && PInRange(pThirds);

		int below = 0;
		int above = 0;
		int outsideInt = 0;

		for (int i = 0; i < N; i++)
		{
			int value = dice.Range(int.MinValue, int.MaxValue);
			outsideInt += value is < int.MinValue or >= int.MaxValue ? 1 : 0;
			below += value < 0 ? 1 : 0;
			above += value >= 0 ? 1 : 0;
		}

		double balance = (below - above) / Math.Sqrt(N);
		pass &= outsideInt == 0 && Math.Abs(balance) < 4;

		return Result(
			pass,
			$"chi-square p by size [{string.Join(", ", parts)}]; Range(0, 3*2^61) mean fraction {F(meanFraction)}, thirds p {F(pThirds)}, outside {outsideHuge}; Range(int.Min, int.Max) sign balance z {F(balance)}, outside {outsideInt}"
		);
	}

	private static CheckResult Bell()
	{
		const int N = 2_000_000;
		Dice dice = new Seed(1011).Dice();
		double[] z = new double[N];
		double sum = 0;

		for (int i = 0; i < N; i++)
		{
			z[i] = dice.Bell(0.0, 1.0);
			sum += z[i];
		}

		double mean = sum / N;
		double m2 = 0;
		double m3 = 0;
		double m4 = 0;

		foreach (double value in z)
		{
			double d = value - mean;
			m2 += d * d;
			m3 += d * d * d;
			m4 += d * d * d * d;
		}

		double variance = m2 / N;
		double skew = (m3 / N) / Math.Pow(variance, 1.5);
		double kurtosis = ((m4 / N) / (variance * variance)) - 3;
		double maxAbs = z.Max(Math.Abs);

		Array.Sort(z);
		double ks = 0;

		for (int i = 0; i < N; i++)
		{
			double cdf = Stats.NormalCdf(z[i]);
			ks = Math.Max(
				ks,
				Math.Max(Math.Abs(((i + 1.0) / N) - cdf), Math.Abs((i / (double)N) - cdf))
			);
		}

		double maxBinDiff = 0;

		for (int edge = 0; edge <= 40; edge++)
		{
			double x = -4 + (edge * 0.2);
			int index = Array.BinarySearch(z, x);
			int below = index < 0 ? ~index : index;
			maxBinDiff = Math.Max(maxBinDiff, Math.Abs(((double)below / N) - Stats.NormalCdf(x)));
		}

		Dice floatDice = new Seed(1012).Dice();
		double fSum = 0;
		double fSquares = 0;

		for (int i = 0; i < 500_000; i++)
		{
			double f = floatDice.Bell(0f, 1f);
			fSum += f;
			fSquares += f * f;
		}

		double fMean = fSum / 500_000;
		double fVariance = (fSquares / 500_000) - (fMean * fMean);

		bool pass =
			Math.Abs(mean) < 0.005
			&& Math.Abs(variance - 1) < 0.01
			&& Math.Abs(skew) < 0.01
			&& Math.Abs(kurtosis + 0.1) < 0.02
			&& ks < 0.01
			&& maxBinDiff < 0.01
			&& maxAbs <= 6
			&& Math.Abs(fMean) < 0.01
			&& Math.Abs(fVariance - 1) < 0.02;

		return Result(
			pass,
			$"2M samples: mean {F(mean)}, var {F(variance)}, skew {F(skew)}, excess kurtosis {F(kurtosis)} (Irwin-Hall 12: -0.1), KS D {F(ks)}, max CDF diff over 40 bins {F(maxBinDiff)}, max |z| {F(maxAbs)}; float 500k: mean {F(fMean)} var {F(fVariance)}"
		);
	}

	private static string PermutationKey(int[] items) => string.Join(',', items);

	private static (double Stat, double P, int Cells) ShuffleChiSquare(
		int size,
		int shuffles,
		Func<int, Dice> diceFor
	)
	{
		Dictionary<string, long> counts = new(StringComparer.Ordinal);

		for (int i = 0; i < shuffles; i++)
		{
			int[] items = [.. Enumerable.Range(0, size)];
			diceFor(i).Shuffle(items.AsSpan());
			string key = PermutationKey(items);
			counts[key] = counts.GetValueOrDefault(key) + 1;
		}

		long factorial = Enumerable.Range(1, size).Aggregate(1, (a, b) => a * b);
		long[] cells = new long[factorial];
		int index = 0;

		foreach (long count in counts.Values)
		{
			cells[index++] = count;
		}

		(double stat, double p) = Stats.ChiSquareUniform(cells);

		return (stat, p, counts.Count);
	}

	private static CheckResult ShuffleUniformity()
	{
		Dice stream3 = new Seed(1012).Dice();
		Dice stream4 = new Seed(1013).Dice();
		(double s3, double p3, int c3) = ShuffleChiSquare(3, 600_000, _ => stream3);
		(double s4, double p4, int c4) = ShuffleChiSquare(4, 2_400_000, _ => stream4);
		(double sk, double pk, int ck) = ShuffleChiSquare(3, 600_000, i =>
			new Seed((ulong)i).Dice()
		);

		return Result(
			PInRange(p3) && PInRange(p4) && PInRange(pk) && c3 == 6 && c4 == 24 && ck == 6,
			$"3 items one stream: {c3}/6 perms chi2 {F(s3)} p {F(p3)}; 4 items: {c4}/24 perms chi2 {F(s4)} p {F(p4)}; 3 items with Seed(i) per shuffle: {ck}/6 perms chi2 {F(sk)} p {F(pk)}"
		);
	}

	private static CheckResult PickAndWeighted()
	{
		const int N = 1_000_000;
		double[] weights = [1, 2, 3, 4, 0];
		int[] items = [0, 1, 2, 3, 4];
		Dice dice = new Seed(1014).Dice();
		long[] picks = new long[5];
		long[] weighted = new long[5];

		for (int i = 0; i < N; i++)
		{
			picks[dice.Pick((IReadOnlyList<int>)items)]++;
			weighted[dice.Weighted(items, item => weights[item])]++;
		}

		(double sPick, double pPick) = Stats.ChiSquareUniform(picks);
		(double sWeighted, double pWeighted) = Stats.ChiSquare(weighted[..4], [0.1, 0.2, 0.3, 0.4]);

		return Result(
			PInRange(pPick) && PInRange(pWeighted) && weighted[4] == 0,
			$"Pick over 5: chi2 {F(sPick)} p {F(pPick)}; Weighted 1,2,3,4,0: chi2 {F(sWeighted)} p {F(pWeighted)}, zero-weight picks {weighted[4]}"
		);
	}

	private static CheckResult SaveLoad()
	{
		Random random = new(14);
		int mismatches = 0;

		for (int i = 0; i < 1000; i++)
		{
			Seed seed = new(NextUnsigned(random));
			Dice dice = seed.Dice();
			dice.Position = (ulong)random.NextInt64(0, 1L << 40);
			DiceState state = dice.Save();
			ulong[] first = [.. Enumerable.Range(0, 10).Select(_ => dice.Bits())];
			Dice restored = Dice.Load(state);
			ulong[] second = [.. Enumerable.Range(0, 10).Select(_ => restored.Bits())];
			mismatches += first.SequenceEqual(second) && restored.Position == dice.Position ? 0 : 1;
		}

		Dice big = new Seed(5).Dice();
		big.Position = 1UL << 63;
		DiceState bigState = big.Save();
		ulong bigValue = big.Bits();
		bool bigRoundTrip =
			Dice.Load(bigState).Bits() == bigValue && bigState.Position == 1UL << 63;

		int steppedMismatches = 0;

		for (int n = 0; n < 1000; n++)
		{
			Dice stepped = new Seed(6).Dice();

			for (int s = 0; s < n; s++)
			{
				stepped.Bits();
			}

			Dice jumped = new Seed(6).Dice();
			jumped.Position = (ulong)n;
			steppedMismatches += stepped.Bits() == jumped.Bits() ? 0 : 1;
		}

		return Result(
			mismatches == 0 && bigRoundTrip && steppedMismatches == 0,
			$"1000 random positions up to 2^40: {mismatches} mismatches; Position 2^63 round trip {bigRoundTrip}; stepping vs setting Position for n < 1000: {steppedMismatches} mismatches"
		);
	}

	private static double PairedCorrelation(Seed a, Seed b, int count) =>
		Stats.Correlation(Doubles(a.Dice(), count), Doubles(b.Dice(), count));

	private static CheckResult StreamIndependence()
	{
		const int N = 1_000_000;
		Seed world = Seed.From("world");
		double siblings = PairedCorrelation(world.At("a"), world.At("b"), N);
		ulong[] starts =
		[
			0,
			1,
			12345,
			1UL << 32,
			1UL << 63,
			ulong.MaxValue - 1,
			0x1234567890ABCDEF,
		];
		double[] adjacent =
		[
			.. starts.Select(s => PairedCorrelation(new Seed(s), new Seed(s + 1), N)),
		];
		double worstAdjacent = adjacent.Max(Math.Abs);
		double xorAdjacent = PairedCorrelation(new Seed(1000), new Seed(1001), N);
		Dice a = new Seed(77).Dice();
		Dice b = new Seed(77 + GAMMA).Dice();
		a.Bits();
		bool shifted = a.Bits() == b.Bits();

		return Result(
			Math.Abs(siblings) < MAX_CORRELATION
				&& worstAdjacent < MAX_CORRELATION
				&& Math.Abs(xorAdjacent) < MAX_CORRELATION,
			$"At(a) vs At(b) r {F(siblings)}; Seed(s) vs Seed(s+1) for {starts.Length} starts: max |r| {F(worstAdjacent)} (all: {string.Join(", ", adjacent.Select(F))}); Seed(1000) vs Seed(1001) r {F(xorAdjacent)}; known SplitMix property, Seed(s+GAMMA) is Seed(s) shifted by one draw: {shifted}"
		);
	}

	internal static void Speed()
	{
		Console.WriteLine();
		Console.WriteLine("Speed (million operations per second)");
		Dice dice = new Seed(1).Dice();
		Seed world = Seed.From("world");
		ulong sink = 0;

		Measure("Dice.Bits()", 50_000_000, () => sink += dice.Bits());
		Measure("Dice.Double()", 50_000_000, () => sink += (ulong)dice.Double());
		Measure("Dice.Range(int)", 50_000_000, () => sink += (ulong)dice.Range(0, 1000));
		Measure("Dice.Bell(0, 1)", 10_000_000, () => sink += (ulong)dice.Bell(0.0, 1.0));
		int index = 0;
		Measure("Seed.At(\"a\",\"b\",i).Double()", 10_000_000, () =>
			sink += (ulong)world.At("a", "b", index++).Double()
		);
		Console.WriteLine($"(sink {sink % 10})");
	}

	private static void Measure(string name, int count, Action step)
	{
		Stopwatch watch = Stopwatch.StartNew();

		for (int i = 0; i < count; i++)
		{
			step();
		}

		Console.WriteLine($"  {name, -34} {count / watch.Elapsed.TotalSeconds / 1e6, 8:F1} M/s");
	}
}

internal static class Stats
{
	internal static long[] Bucket(double[] values)
	{
		long[] counts = new long[1000];

		foreach (double value in values)
		{
			counts[(int)(value * 1000)]++;
		}

		return counts;
	}

	internal static (double Stat, double P) ChiSquareUniform(long[] counts) =>
		ChiSquare(counts, [.. counts.Select(_ => 1.0 / counts.Length)]);

	internal static (double Stat, double P) ChiSquare(long[] counts, double[] probabilities)
	{
		double total = counts.Sum();
		double stat = 0;

		for (int i = 0; i < counts.Length; i++)
		{
			double expected = total * probabilities[i];
			stat += (counts[i] - expected) * (counts[i] - expected) / expected;
		}

		int degrees = counts.Length - 1;

		return (stat, GammaQ(degrees / 2.0, stat / 2.0));
	}

	internal static double Correlation(ReadOnlySpan<double> a, ReadOnlySpan<double> b)
	{
		int n = a.Length;
		double meanA = 0;
		double meanB = 0;

		for (int i = 0; i < n; i++)
		{
			meanA += a[i];
			meanB += b[i];
		}

		meanA /= n;
		meanB /= n;
		double covariance = 0;
		double varianceA = 0;
		double varianceB = 0;

		for (int i = 0; i < n; i++)
		{
			double da = a[i] - meanA;
			double db = b[i] - meanB;
			covariance += da * db;
			varianceA += da * da;
			varianceB += db * db;
		}

		return covariance / Math.Sqrt(varianceA * varianceB);
	}

	internal static double NormalCdf(double x) => 0.5 * Erfc(-x / Math.Sqrt(2));

	private static double Erfc(double x)
	{
		double z = Math.Abs(x);
		double t = 1 / (1 + (0.5 * z));
		double[] coefficients =
		[
			-1.26551223,
			1.00002368,
			0.37409196,
			0.09678418,
			-0.18628806,
			0.27886807,
			-1.13520398,
			1.48851587,
			-0.82215223,
			0.17087277,
		];
		double series = 0;

		for (int i = coefficients.Length - 1; i >= 0; i--)
		{
			series = coefficients[i] + (t * series);
		}

		double polynomial = (-z * z) + series;
		double result = t * Math.Exp(polynomial);

		return x >= 0 ? result : 2 - result;
	}

	private static double LogGamma(double x)
	{
		double[] coefficients =
		[
			76.18009172947146,
			-86.50532032941677,
			24.01409824083091,
			-1.231739572450155,
			0.1208650973866179e-2,
			-0.5395239384953e-5,
		];
		double y = x;
		double tmp = x + 5.5;
		tmp -= (x + 0.5) * Math.Log(tmp);
		double series = 1.000000000190015;

		foreach (double c in coefficients)
		{
			y += 1;
			series += c / y;
		}

		return -tmp + Math.Log(2.5066282746310005 * series / x);
	}

	/// <summary>Upper regularised incomplete gamma Q(a, x).</summary>
	private static double GammaQ(double a, double x)
	{
		if (x <= 0)
		{
			return 1;
		}

		return x < a + 1 ? 1 - GammaSeries(a, x) : GammaContinuedFraction(a, x);
	}

	private static double GammaSeries(double a, double x)
	{
		double ap = a;
		double sum = 1 / a;
		double term = sum;

		for (int n = 0; n < 10_000; n++)
		{
			ap += 1;
			term *= x / ap;
			sum += term;

			if (Math.Abs(term) < Math.Abs(sum) * 1e-15)
			{
				break;
			}
		}

		return sum * Math.Exp(-x + (a * Math.Log(x)) - LogGamma(a));
	}

	private static double GammaContinuedFraction(double a, double x)
	{
		const double TINY = 1e-300;
		double b = x + 1 - a;
		double c = 1 / TINY;
		double d = 1 / b;
		double h = d;

		for (int i = 1; i < 10_000; i++)
		{
			double an = -i * (i - a);
			b += 2;
			d = (an * d) + b;
			d = Math.Abs(d) < TINY ? TINY : d;
			c = b + (an / c);
			c = Math.Abs(c) < TINY ? TINY : c;
			d = 1 / d;
			double delta = d * c;
			h *= delta;

			if (Math.Abs(delta - 1) < 1e-15)
			{
				break;
			}
		}

		return Math.Exp(-x + (a * Math.Log(x)) - LogGamma(a)) * h;
	}
}
