using Auxil.Maths;

namespace Auxil.Tests.Maths;

/// <summary>Utility response curves: presets, clamping, inversion and JSON.</summary>
public sealed class ScoreCurveTests
{
	[Theory]
	[InlineData(0.2, 0.018)]
	[InlineData(0.5, 0.269)]
	[InlineData(0.6, 0.5)]
	[InlineData(0.8, 0.881)]
	public void Logistic_MatchesTheDocumentedTable(double x, double expected) =>
		ScoreCurve.Logistic(0.6, 10).At(x).ShouldBe(expected, 0.001);

	[Fact]
	public void Logistic_IsExactlyHalfAtTheMidpoint() =>
		ScoreCurve.Logistic(0.6, 10).At(0.6).ShouldBe(0.5);

	[Fact]
	public void Logistic_DefaultsAndNegativeSteepness()
	{
		ScoreCurve.Logistic().At(0.5).ShouldBe(0.5);
		ScoreCurve.Logistic(0.5, -10).At(0.0).ShouldBeGreaterThan(0.99);
		ScoreCurve.Logistic(0.5, -10).At(1.0).ShouldBeLessThan(0.01);
	}

	[Fact]
	public void Step_JumpsAtTheThreshold()
	{
		ScoreCurve step = ScoreCurve.Step(0.6);

		step.At(0.5).ShouldBe(0.0);
		step.At(0.5999999).ShouldBe(0.0);
		step.At(0.6).ShouldBe(1.0);
		step.At(1.0).ShouldBe(1.0);
	}

	[Fact]
	public void Linear_IsTheInputAndTakesASlopeAndOffset()
	{
		ScoreCurve.Linear().At(0.3).ShouldBe(0.3);
		ScoreCurve.Linear(0.5, 0.25).At(0.5).ShouldBe(0.5);
		ScoreCurve.Linear(2, -0.5).At(0.1).ShouldBe(0.0);
		ScoreCurve.Linear(2, -0.5).At(0.9).ShouldBe(1.0);
	}

	[Fact]
	public void Quadratic_RaisesToAPower()
	{
		ScoreCurve.Quadratic().At(0.5).ShouldBe(0.25);
		ScoreCurve.Quadratic(3).At(0.5).ShouldBe(0.125);
		ScoreCurve.Quadratic(0.5).At(0.25).ShouldBe(0.5);
		ScoreCurve.Quadratic().At(0.0).ShouldBe(0.0);
		ScoreCurve.Quadratic().At(1.0).ShouldBe(1.0);
	}

	[Fact]
	public void Inverse_IsOneMinusTheInput()
	{
		ScoreCurve.Inverse().At(0.25).ShouldBe(0.75);
		ScoreCurve.Inverse().At(0.0).ShouldBe(1.0);
	}

	[Fact]
	public void FromCurve_ReadsTheCurveAndCutsTheScore()
	{
		Curve curve = new(CurveShape.Linear, (0, 0.0), (0.5, 2.0), (1, -1.0));
		ScoreCurve score = ScoreCurve.FromCurve(curve);

		score.At(0.25).ShouldBe(1.0);
		score.At(0.5).ShouldBe(1.0);
		score.At(1.0).ShouldBe(0.0);
		score.At(0.125).ShouldBe(0.5);
	}

	[Fact]
	public void At_CutsTheInputToZeroAndOne()
	{
		ScoreCurve.Linear().At(-5.0).ShouldBe(0.0);
		ScoreCurve.Linear().At(5.0).ShouldBe(1.0);
		ScoreCurve.Quadratic().At(double.PositiveInfinity).ShouldBe(1.0);
		ScoreCurve.Step(0.6).At(double.NegativeInfinity).ShouldBe(0.0);
	}

	[Fact]
	public void At_RejectsNaN() =>
		Should
			.Throw<ArgumentOutOfRangeException>(() => ScoreCurve.Linear().At(double.NaN))
			.ParamName.ShouldBe("x");

	[Fact]
	public void At_HasAFloatOverload() => ScoreCurve.Linear().At(0.5f).ShouldBe(0.5f);

	[Fact]
	public void Inverted_FlipsTheScoreAndFlipsBack()
	{
		ScoreCurve logistic = ScoreCurve.Logistic(0.6, 10);

		logistic.Inverted().At(0.2).ShouldBe(1.0 - logistic.At(0.2));
		logistic.Inverted().Inverted().At(0.2).ShouldBe(logistic.At(0.2));
		ScoreCurve.Step(0.5).Inverted().At(0.7).ShouldBe(0.0);
	}

	[Fact]
	public void Factories_RejectBadNumbers()
	{
		Should.Throw<ArgumentOutOfRangeException>(() => ScoreCurve.Quadratic(0));
		Should.Throw<ArgumentOutOfRangeException>(() => ScoreCurve.Quadratic(-1));
		Should.Throw<ArgumentOutOfRangeException>(() => ScoreCurve.Quadratic(double.NaN));
		Should.Throw<ArgumentOutOfRangeException>(() => ScoreCurve.Logistic(double.NaN));
		Should.Throw<ArgumentOutOfRangeException>(() =>
			ScoreCurve.Logistic(0.5, double.PositiveInfinity)
		);
		Should.Throw<ArgumentOutOfRangeException>(() => ScoreCurve.Step(double.NaN));
		Should.Throw<ArgumentOutOfRangeException>(() => ScoreCurve.Linear(double.NaN, 0));
		Should.Throw<ArgumentOutOfRangeException>(() => ScoreCurve.Linear(1, double.NaN));
	}

	[Theory]
	[InlineData("{ \"type\": \"logistic\", \"midpoint\": 0.6, \"steepness\": 10 }", 0.2)]
	[InlineData("{ \"type\": \"step\", \"threshold\": 0.6 }", 0.6)]
	[InlineData("{ \"type\": \"inverse\" }", 0.3)]
	[InlineData("{ \"type\": \"linear\", \"slope\": 0.5, \"offset\": 0.1 }", 0.3)]
	[InlineData("{ \"type\": \"quadratic\", \"exponent\": 3 }", 0.5)]
	[InlineData("{ \"type\": \"Logistic\", \"inverted\": true }", 0.5)]
	[InlineData(
		"{ \"type\": \"curve\", \"curve\": { \"shape\": \"smooth\", \"points\": [[0, 0], [0.5, 0.2], [1, 1]] } }",
		0.4
	)]
	public void FromJson_RoundTripsThroughToJson(string json, double x)
	{
		ScoreCurve first = ScoreCurve.FromJson(json);
		ScoreCurve second = ScoreCurve.FromJson(first.ToJson());

		second.At(x).ShouldBe(first.At(x));
		second.ToJson().ShouldBe(first.ToJson());
	}

	[Fact]
	public void FromJson_ReadsTheDocumentedFormats()
	{
		ScoreCurve
			.FromJson("{ \"type\": \"logistic\", \"midpoint\": 0.6, \"steepness\": 10 }")
			.At(0.8)
			.ShouldBe(0.881, 0.001);
		ScoreCurve.FromJson("{ \"type\": \"step\", \"threshold\": 0.6 }").At(0.6).ShouldBe(1.0);
		ScoreCurve.FromJson("{ \"type\": \"logistic\", \"inverted\": true }").At(0.5).ShouldBe(0.5);
		ScoreCurve
			.FromJson("{ \"type\": \"step\", \"threshold\": 0.6, \"inverted\": true }")
			.At(0.5)
			.ShouldBe(1.0);
		ScoreCurve
			.FromJson(
				"{ \"type\": \"curve\", \"curve\": { \"shape\": \"linear\", \"points\": [[0, 1], [1, 0]] } }"
			)
			.At(0.25)
			.ShouldBe(0.75);
	}

	[Fact]
	public void ToJson_WritesTheTypeAndItsNumbers()
	{
		ScoreCurve
			.Logistic(0.6, 10)
			.ToJson()
			.ShouldBe("{\"type\":\"logistic\",\"midpoint\":0.6,\"steepness\":10}");
		ScoreCurve
			.Step(0.6)
			.Inverted()
			.ToJson()
			.ShouldBe("{\"type\":\"step\",\"threshold\":0.6,\"inverted\":true}");
		ScoreCurve.Inverse().ToJson().ShouldBe("{\"type\":\"inverse\"}");
		ScoreCurve
			.FromCurve(new Curve(CurveShape.Step, (0, 1)))
			.ToJson()
			.ShouldBe("{\"type\":\"curve\",\"curve\":{\"shape\":\"step\",\"points\":[[0,1]]}}");
	}

	[Theory]
	[InlineData("nope", "not valid")]
	[InlineData("5", "must be an object")]
	[InlineData("{ }", "needs a \"type\"")]
	[InlineData("{ \"type\": 4 }", "needs a \"type\"")]
	[InlineData("{ \"type\": \"wiggly\" }", "\"wiggly\"")]
	[InlineData("{ \"type\": \"step\" }", "needs a \"threshold\"")]
	[InlineData(
		"{ \"type\": \"step\", \"threshold\": \"high\" }",
		"\"threshold\" must be a number"
	)]
	[InlineData("{ \"type\": \"curve\" }", "needs a \"curve\" object")]
	[InlineData("{ \"type\": \"curve\", \"curve\": { \"points\": [] } }", "at least one point")]
	[InlineData("{ \"type\": \"quadratic\", \"exponent\": -2 }", "greater than 0")]
	[InlineData(
		"{ \"type\": \"inverse\", \"inverted\": \"yes\" }",
		"\"inverted\" must be true or false"
	)]
	public void FromJson_ExplainsWhatIsWrong(string json, string expected) =>
		Should
			.Throw<FormatException>(() => ScoreCurve.FromJson(json))
			.Message.ShouldContain(expected);
}
