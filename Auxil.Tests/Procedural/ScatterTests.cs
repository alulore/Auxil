using System.Numerics;
using Auxil.Procedural;
using Auxil.Randomness;

namespace Auxil.Tests.Procedural;

/// <summary>Tests for Poisson disc scatter: spacing, bounds, determinism, masks and coverage.</summary>
public sealed class ScatterTests
{
	private const float WIDTH = 120;
	private const float HEIGHT = 80;
	private const float MIN_DISTANCE = 5;

	[Fact]
	public void GoldenValues_BreakSavedWorldsIfChanged()
	{
		IReadOnlyList<Vector2> points = Scatter.Points(new Seed(42).Dice(), 50, 50, 4);

		points.Count.ShouldBe(109);
		points[0].ShouldBe(new Vector2(37.078243f, 7.995519f));
		points[1].ShouldBe(new Vector2(34.585297f, 0.604002f));
		points[^1].ShouldBe(new Vector2(49.680916f, 42.991467f));
	}

	[Fact]
	public void Points_StayInsideTheArea() =>
		Scatter
			.Points(new Seed(1).Dice(), WIDTH, HEIGHT, MIN_DISTANCE)
			.ShouldAllBe(p => p.X >= 0 && p.X < WIDTH && p.Y >= 0 && p.Y < HEIGHT);

	[Fact]
	public void NoTwoPoints_AreCloserThanMinDistance() =>
		ClosestPair(Scatter.Points(new Seed(1).Dice(), WIDTH, HEIGHT, MIN_DISTANCE))
			.ShouldBeGreaterThanOrEqualTo(MIN_DISTANCE);

	[Fact]
	public void Points_CoverTheAreaReasonably()
	{
		IReadOnlyList<Vector2> points = Scatter.Points(
			new Seed(1).Dice(),
			WIDTH,
			HEIGHT,
			MIN_DISTANCE
		);
		double bound = 0.5 * WIDTH * HEIGHT / (MIN_DISTANCE * MIN_DISTANCE);

		points.Count.ShouldBeGreaterThan((int)bound);
		points.Count.ShouldBeLessThan(
			(int)(0.9069 * WIDTH * HEIGHT / (MIN_DISTANCE * MIN_DISTANCE))
		);
	}

	[Fact]
	public void SameDice_GivesTheSamePointsInTheSameOrder() =>
		Scatter
			.Points(new Seed(8).Dice(), WIDTH, HEIGHT, MIN_DISTANCE)
			.ShouldBe(Scatter.Points(new Seed(8).Dice(), WIDTH, HEIGHT, MIN_DISTANCE));

	[Fact]
	public void DifferentSeeds_GiveDifferentPoints() =>
		Scatter
			.Points(new Seed(8).Dice(), WIDTH, HEIGHT, MIN_DISTANCE)
			.ShouldNotBe(Scatter.Points(new Seed(9).Dice(), WIDTH, HEIGHT, MIN_DISTANCE));

	[Fact]
	public void Dice_IsAdvanced()
	{
		Dice dice = new Seed(8).Dice();
		Scatter.Points(dice, WIDTH, HEIGHT, MIN_DISTANCE);

		dice.Position.ShouldBeGreaterThan(0UL);
	}

	[Fact]
	public void Mask_IsRespectedAndKeepsSpacing()
	{
		IReadOnlyList<Vector2> points = Scatter.Points(
			new Seed(3).Dice(),
			WIDTH,
			HEIGHT,
			MIN_DISTANCE,
			allowed: p => p.X < 60 || p.Y > 40
		);

		points.Count.ShouldBeGreaterThan(50);
		points.ShouldAllBe(p => p.X < 60 || p.Y > 40);
		ClosestPair(points).ShouldBeGreaterThanOrEqualTo(MIN_DISTANCE);
	}

	[Fact]
	public void Mask_ThatAllowsNothing_GivesNoPoints() =>
		Scatter
			.Points(new Seed(3).Dice(), WIDTH, HEIGHT, MIN_DISTANCE, allowed: _ => false)
			.ShouldBeEmpty();

	[Fact]
	public void MaskedIslands_BothGetPoints()
	{
		IReadOnlyList<Vector2> points = Scatter.Points(
			new Seed(3).Dice(),
			WIDTH,
			HEIGHT,
			MIN_DISTANCE,
			allowed: IslandsOnly
		);

		points.Count(p => p.X < 35).ShouldBeGreaterThan(20);
		points.Count(p => p.X > 85).ShouldBeGreaterThan(20);
		points.ShouldAllBe(p => IslandsOnly(p));
		ClosestPair(points).ShouldBeGreaterThanOrEqualTo(MIN_DISTANCE);
	}

	[Fact]
	public void MaskedIslands_StayDeterministicAndCoverTheirArea()
	{
		IReadOnlyList<Vector2> points = Scatter.Points(
			new Seed(3).Dice(),
			WIDTH,
			HEIGHT,
			MIN_DISTANCE,
			allowed: IslandsOnly
		);
		double islandArea = 2 * 35 * HEIGHT;

		points.ShouldBe(
			Scatter.Points(new Seed(3).Dice(), WIDTH, HEIGHT, MIN_DISTANCE, allowed: IslandsOnly)
		);
		points.Count.ShouldBeGreaterThan((int)(0.5 * islandArea / (MIN_DISTANCE * MIN_DISTANCE)));
		points.Count.ShouldBeLessThan(
			(int)(0.9069 * islandArea / (MIN_DISTANCE * MIN_DISTANCE)) + 40
		);
	}

	[Fact]
	public void MoreAttempts_PackTighter() =>
		Scatter
			.Points(new Seed(3).Dice(), WIDTH, HEIGHT, MIN_DISTANCE, 60)
			.Count.ShouldBeGreaterThan(
				Scatter.Points(new Seed(3).Dice(), WIDTH, HEIGHT, MIN_DISTANCE, 2).Count
			);

	[Fact]
	public void BadArguments_Throw()
	{
		Dice dice = new Seed(1).Dice();

		Should.Throw<ArgumentOutOfRangeException>(() => Scatter.Points(dice, 0, 10, 1));
		Should.Throw<ArgumentOutOfRangeException>(() => Scatter.Points(dice, 10, -1, 1));
		Should.Throw<ArgumentOutOfRangeException>(() => Scatter.Points(dice, 10, 10, 0));
		Should.Throw<ArgumentOutOfRangeException>(() => Scatter.Points(dice, 10, 10, float.NaN));
		Should.Throw<ArgumentOutOfRangeException>(() => Scatter.Points(dice, 10, 10, 1, 0));
	}

	private static float ClosestPair(IReadOnlyList<Vector2> points) =>
		Enumerable
			.Range(0, points.Count)
			.SelectMany(i =>
				Enumerable
					.Range(i + 1, points.Count - i - 1)
					.Select(j => Vector2.Distance(points[i], points[j]))
			)
			.Min();

	private static bool IslandsOnly(Vector2 point) => point.X is < 35 or > 85;
}
