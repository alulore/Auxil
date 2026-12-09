using Auxil.Maths;

namespace Auxil.Tests.Maths;

/// <summary>Keyframe curves: shapes, validation and JSON.</summary>
public sealed class CurveTests
{
	private static Curve Grief(CurveShape shape) => new(shape, (0, 1), (7, 1), (17, 0.6), (50, 0));

	[Theory]
	[InlineData(CurveShape.Linear)]
	[InlineData(CurveShape.Smooth)]
	[InlineData(CurveShape.Step)]
	public void GriefExample_HoldsAndEndsWhereItShould(CurveShape shape)
	{
		Curve curve = Grief(shape);

		curve.At(3.0).ShouldBe(1.0);
		curve.At(7.0).ShouldBe(1.0);
		curve.At(50.0).ShouldBe(0.0);
		curve.At(100.0).ShouldBe(0.0);
		curve.At(-10.0).ShouldBe(1.0);
	}

	[Fact]
	public void Smooth_NeverRisesAcrossTheGriefExample() =>
		IsNonIncreasing(Grief(CurveShape.Smooth), 0, 60, 6000).ShouldBeTrue();

	[Fact]
	public void Smooth_StaysBetweenNeighbouringPoints()
	{
		Curve curve = Grief(CurveShape.Smooth);

		curve.At(12.0).ShouldBeInRange(0.6, 1.0);
		curve.At(30.0).ShouldBeInRange(0.0, 0.6);
		curve.At(17.0).ShouldBe(0.6);
	}

	[Fact]
	public void Smooth_DoesNotOvershootASharpRise()
	{
		Curve curve = new(CurveShape.Smooth, (0, 0), (1, 0), (2, 10), (3, 10), (4, 10));

		StaysWithin(curve, 0, 4, 0, 10).ShouldBeTrue();
		IsNonDecreasing(curve, 0, 4, 4000).ShouldBeTrue();
	}

	[Fact]
	public void Smooth_LimitsSlopesWhenNeighbouringSegmentsDifferALot()
	{
		Curve curve = new(CurveShape.Smooth, (0, 0), (1, 0.1), (2, 10), (3, 10.1));

		IsNonDecreasing(curve, 0, 3, 3000).ShouldBeTrue();
		StaysWithin(curve, 0, 1, 0, 0.1).ShouldBeTrue();
		StaysWithin(curve, 1, 2, 0.1, 10).ShouldBeTrue();
		StaysWithin(curve, 2, 3, 10, 10.1).ShouldBeTrue();
		curve.At(1.5).ShouldBeLessThan(5.1);
		curve.At(1.1).ShouldBeLessThan(1.0);
	}

	[Fact]
	public void Smooth_PassesThroughEveryPointAndIsFlatAtAPeak()
	{
		Curve curve = new(CurveShape.Smooth, (0, 0), (1, 5), (2, 0), (3, 2));

		curve.At(1.0).ShouldBe(5.0);
		curve.At(2.0).ShouldBe(0.0);
		curve.At(0.9).ShouldBeLessThanOrEqualTo(5.0);
		curve.At(1.1).ShouldBeLessThanOrEqualTo(5.0);
		curve.At(1.5).ShouldBeInRange(0.0, 5.0);
	}

	[Fact]
	public void Linear_InterpolatesStraightBetweenPoints()
	{
		Curve curve = Grief(CurveShape.Linear);

		curve.At(12.0).ShouldBe(0.8);
		curve.At(33.5).ShouldBe(0.3, 1e-12);
	}

	[Fact]
	public void Step_HoldsEachValueUntilTheNextPoint()
	{
		Curve curve = new(CurveShape.Step, (0, 1), (10, 5), (20, 2));

		curve.At(9.999).ShouldBe(1.0);
		curve.At(10.0).ShouldBe(5.0);
		curve.At(19.999).ShouldBe(5.0);
		curve.At(20.0).ShouldBe(2.0);
	}

	[Fact]
	public void Points_AreSortedByX()
	{
		Curve curve = new(CurveShape.Linear, (10, 1), (0, 0), (5, 2));

		curve.Points.ShouldBe([(0, 0), (5, 2), (10, 1)]);
		curve.At(2.5).ShouldBe(1.0);
	}

	[Fact]
	public void OnePoint_IsAConstant()
	{
		Curve curve = new(CurveShape.Smooth, (3, 7));

		curve.At(-100.0).ShouldBe(7.0);
		curve.At(3.0).ShouldBe(7.0);
		curve.At(100.0).ShouldBe(7.0);
	}

	[Fact]
	public void TwoPoints_Smooth_StartsAndEndsOnThePoints()
	{
		Curve curve = new(CurveShape.Smooth, (0, 0), (10, 4));

		curve.At(0.0).ShouldBe(0.0);
		curve.At(5.0).ShouldBe(2.0);
		curve.At(10.0).ShouldBe(4.0);
	}

	[Fact]
	public void Constructor_AcceptsASequence()
	{
		IEnumerable<(double X, double Y)> points = [(0, 0), (2, 4)];

		new Curve(CurveShape.Linear, points).At(1.0).ShouldBe(2.0);
	}

	[Fact]
	public void At_ReturnsNaNForNaN() =>
		double.IsNaN(Grief(CurveShape.Linear).At(double.NaN)).ShouldBeTrue();

	[Fact]
	public void At_HasAFloatOverload() => Grief(CurveShape.Linear).At(12f).ShouldBe(0.8f);

	[Fact]
	public void Constructor_RejectsNoPoints() =>
		Should
			.Throw<ArgumentException>(() => new Curve(CurveShape.Linear, []))
			.Message.ShouldContain("at least one point");

	[Fact]
	public void Constructor_RejectsDuplicateX() =>
		Should
			.Throw<ArgumentException>(() => new Curve(CurveShape.Linear, (1, 0), (2, 1), (1, 5)))
			.Message.ShouldContain("X = 1");

	[Theory]
	[InlineData(double.NaN, 0.0)]
	[InlineData(double.PositiveInfinity, 0.0)]
	[InlineData(0.0, double.NaN)]
	[InlineData(0.0, double.NegativeInfinity)]
	public void Constructor_RejectsPointsThatAreNotFinite(double x, double y) =>
		Should
			.Throw<ArgumentException>(() => new Curve(CurveShape.Linear, (x, y), (5, 5)))
			.Message.ShouldContain("finite");

	[Fact]
	public void Constructor_RejectsAnUnknownShape() =>
		Should.Throw<ArgumentOutOfRangeException>(() => new Curve((CurveShape)9, (0, 0)));

	[Fact]
	public void ToJson_WritesTheDocumentedFormat() =>
		Grief(CurveShape.Smooth)
			.ToJson()
			.ShouldBe("{\"shape\":\"smooth\",\"points\":[[0,1],[7,1],[17,0.6],[50,0]]}");

	[Theory]
	[InlineData(CurveShape.Linear)]
	[InlineData(CurveShape.Smooth)]
	[InlineData(CurveShape.Step)]
	public void Json_RoundTrips(CurveShape shape)
	{
		Curve original = new(shape, (0, 1), (7.5, 1e-7), (17, -0.6), (1e20, 0.1 + 0.2));

		Curve copy = Curve.FromJson(original.ToJson());

		copy.Shape.ShouldBe(shape);
		copy.Points.ShouldBe(original.Points);
		copy.At(9.0).ShouldBe(original.At(9.0));
	}

	[Fact]
	public void FromJson_ReadsTheDocumentedFormat()
	{
		Curve curve = Curve.FromJson(
			"{ \"shape\": \"smooth\", \"points\": [[0, 1], [7, 1], [17, 0.6], [50, 0]] }"
		);

		curve.Shape.ShouldBe(CurveShape.Smooth);
		curve.At(3.0).ShouldBe(1.0);
		curve.At(50.0).ShouldBe(0.0);
	}

	[Fact]
	public void FromJson_DefaultsToLinearAndIgnoresCase()
	{
		Curve.FromJson("{ \"points\": [[0, 0], [1, 1]] }").Shape.ShouldBe(CurveShape.Linear);
		Curve
			.FromJson("{ \"shape\": \"STEP\", \"points\": [[0, 0]] }")
			.Shape.ShouldBe(CurveShape.Step);
	}

	[Theory]
	[InlineData("not json", "not valid")]
	[InlineData("[1, 2]", "must be an object")]
	[InlineData("{ \"shape\": \"linear\" }", "\"points\" array")]
	[InlineData("{ \"shape\": \"wavy\", \"points\": [[0, 0]] }", "\"wavy\"")]
	[InlineData("{ \"shape\": 3, \"points\": [[0, 0]] }", "\"shape\" must be")]
	[InlineData("{ \"points\": 5 }", "array of [x, y] pairs")]
	[InlineData("{ \"points\": [[0, 0], [1]] }", "point 1 must be a pair")]
	[InlineData("{ \"points\": [[0, \"a\"]] }", "point 0 must be a pair")]
	[InlineData("{ \"points\": [[0, 0], [0, 1]] }", "X = 0")]
	[InlineData("{ \"points\": [] }", "at least one point")]
	public void FromJson_ExplainsWhatIsWrong(string json, string expected) =>
		Should.Throw<FormatException>(() => Curve.FromJson(json)).Message.ShouldContain(expected);

	private static bool IsNonIncreasing(Curve curve, double from, double to, int steps) =>
		Sample(curve, from, to, steps)
			.Zip(Sample(curve, from, to, steps).Skip(1))
			.All(pair => pair.Second <= pair.First);

	private static bool IsNonDecreasing(Curve curve, double from, double to, int steps) =>
		Sample(curve, from, to, steps)
			.Zip(Sample(curve, from, to, steps).Skip(1))
			.All(pair => pair.Second >= pair.First);

	private static bool StaysWithin(Curve curve, double from, double to, double min, double max) =>
		Sample(curve, from, to, 4000).All(value => value >= min && value <= max);

	private static IEnumerable<double> Sample(Curve curve, double from, double to, int steps) =>
		Enumerable.Range(0, steps + 1).Select(i => curve.At(from + ((to - from) * i / steps)));
}
