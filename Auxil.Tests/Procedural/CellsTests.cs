using System.Numerics;
using Auxil.Procedural;
using Auxil.Randomness;

namespace Auxil.Tests.Procedural;

/// <summary>Tests for cellular noise: golden values, brute-force agreement and region identity.</summary>
public sealed class CellsTests
{
	private const double SIZE = 2.5;

	private readonly Cells _cells = new(new Seed(42), SIZE);

	[Fact]
	public void GoldenValues_BreakSavedWorldsIfChanged()
	{
		CellHit hit = new Cells(new Seed(42), 2).At(2.5, 3.5);

		hit.Id.ShouldBe(6753618193022884648UL);
		hit.Point.ShouldBe(new Vector2(3.7480044f, 2.7322288f));
		hit.Distance.ShouldBe(1.4652602201620883);
		hit.SecondDistance.ShouldBe(1.967639419181336);
	}

	[Fact]
	public void Nearest_MatchesBruteForceOverSevenBySeven()
	{
		(double X, double Y, double Z)[] positions = NoiseSamples.Positions(20_000);

		positions
			.Select(p =>
				_cells.At(p.X / 10, p.Y / 10).Distance - BruteForce(p.X / 10, p.Y / 10).First
			)
			.ShouldAllBe(gap => Math.Abs(gap) < 1e-5);
	}

	[Fact]
	public void SecondNearest_MatchesBruteForceWhenWithinOneCell()
	{
		(double X, double Y, double Z)[] positions = NoiseSamples.Positions(20_000);

		positions
			.Select(p =>
				(Hit: _cells.At(p.X / 10, p.Y / 10), Truth: BruteForce(p.X / 10, p.Y / 10))
			)
			.Where(pair => pair.Truth.Second <= SIZE)
			.ShouldAllBe(pair => Math.Abs(pair.Hit.SecondDistance - pair.Truth.Second) < 1e-5);
	}

	[Fact]
	public void Distance_IsNeverAboveSecondDistance() =>
		NoiseSamples
			.Positions(20_000)
			.Select(p => _cells.At(p.X, p.Y))
			.ShouldAllBe(hit => hit.Distance <= hit.SecondDistance && hit.Distance >= 0);

	[Fact]
	public void Id_IsConstantInsideARegion()
	{
		CellHit centre = _cells.At(0.3, 0.4);
		Vector2 point = centre.Point;

		Enumerable
			.Range(0, 200)
			.Select(i =>
				_cells.At(point.X + (((i % 20) - 10) * 0.004), point.Y + (((i / 20) - 5) * 0.004))
			)
			.ShouldAllBe(hit => hit.Point == point && hit.Id == centre.Id);
	}

	[Fact]
	public void Id_IsOneToOneWithThePoint()
	{
		CellHit[] hits = NoiseSamples
			.Positions(20_000)
			.Select(p => _cells.At(p.X / 5, p.Y / 5))
			.ToArray();

		hits.Select(h => h.Id)
			.Distinct()
			.Count()
			.ShouldBe(hits.Select(h => h.Point).Distinct().Count());
		hits.Select(h => h.Id).Distinct().Count().ShouldBeGreaterThan(100);
	}

	[Fact]
	public void Id_DiffersBetweenNeighbouringRegions()
	{
		CellHit left = _cells.At(0.3, 0.4);
		CellHit right = _cells.At(left.Point.X + (SIZE * 1.5f), left.Point.Y);

		right.Id.ShouldNotBe(left.Id);
		right.Point.ShouldNotBe(left.Point);
	}

	[Fact]
	public void PointItself_HasZeroDistance()
	{
		Vector2 point = _cells.At(7.7, -3.1).Point;

		_cells.At(point.X, point.Y).Distance.ShouldBe(0, 1e-5);
	}

	[Fact]
	public void BordersAreWhereTheTwoDistancesMeet()
	{
		double[] gaps = NoiseSamples
			.Positions(20_000)
			.Select(p => _cells.At(p.X, p.Y))
			.Select(hit => hit.SecondDistance - hit.Distance)
			.ToArray();

		gaps.Min().ShouldBeLessThan(0.01);
		gaps.Max().ShouldBeGreaterThan(1);
	}

	[Fact]
	public void DifferentSeeds_PlaceDifferentPoints() =>
		new Cells(new Seed(43), SIZE).At(1, 1).Point.ShouldNotBe(_cells.At(1, 1).Point);

	[Fact]
	public void FloatOverload_AgreesWithDouble() =>
		_cells.At(1.25f, -3.5f).ShouldBe(_cells.At(1.25, -3.5));

	[Fact]
	public void CellSize_ScalesThePattern()
	{
		Cells big = new(new Seed(42), 2 * SIZE);

		big.At(6, 8).Distance.ShouldBe(_cells.At(3, 4).Distance * 2, 1e-6);
	}

	[Fact]
	public void BadCellSize_Throws() =>
		Should.Throw<ArgumentOutOfRangeException>(() => new Cells(new Seed(1), 0));

	private (double First, double Second) BruteForce(double x, double y)
	{
		double px = x / SIZE;
		double py = y / SIZE;
		long cx = (long)Math.Floor(px);
		long cy = (long)Math.Floor(py);

		double[] distances = Enumerable
			.Range(-3, 7)
			.SelectMany(dy => Enumerable.Range(-3, 7).Select(dx => (dx, dy)))
			.Select(offset => FeaturePoint(cx + offset.dx, cy + offset.dy))
			.Select(p => Math.Sqrt(((p.X - px) * (p.X - px)) + ((p.Y - py) * (p.Y - py))) * SIZE)
			.Order()
			.ToArray();

		return (distances[0], distances[1]);
	}

	private (double X, double Y) FeaturePoint(long i, long j)
	{
		ulong hash = NoiseCore.Hash(_cells.Key, i, j, 0);

		return (i + NoiseCore.Unit(hash), j + NoiseCore.UnitHigh(hash));
	}
}
