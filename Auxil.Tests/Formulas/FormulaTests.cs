using System.Globalization;
using Auxil.Formulas;
using Auxil.Randomness;

namespace Auxil.Tests.Formulas;

/// <summary>Tests for formulas: working out, normal form, mistakes in the text and missing numbers.</summary>
public sealed class FormulaTests
{
	private static readonly FormulaSchema Schema = new FormulaSchema()
		.Number("level", min: 1)
		.Number("strength")
		.Number("zero")
		.Function("price_of", 2, args => (args[0] * 10) + args[1]);

	[Fact]
	public void Value()
	{
		Cases.Each(
			(string text, double expected, string normal) =>
			{
				Formula formula = Formula.Parse(text, Schema);

				formula.Value(Values()).ShouldBe(expected);
				formula.ToString().ShouldBe(normal);
			},
			[
				("10 + level * 2", 20, "10 + level * 2"),
				("(10+level)*2", 30, "(10 + level) * 2"),
				("20 - level - 3", 12, "20 - level - 3"),
				("20 - (level - 3)", 18, "20 - (level - 3)"),
				("60 / level / 2", 6, "60 / level / 2"),
				("60 / (level * 2)", 6, "60 / (level * 2)"),
				("((level)) * (2)", 10, "level * 2"),
				("-level + 2", -3, "-level + 2"),
				("-(level + 2)", -7, "-(level + 2)"),
				("level*-2", -10, "level * -2"),
				("level -1", 4, "level - 1"),
				("0.5 * strength", 7, "0.5 * strength"),
				("min(level, strength, 3)", 3, "min(level, strength, 3)"),
				("max(level, strength, 3)", 14, "max(level, strength, 3)"),
				("clamp(strength, 0, 10)", 10, "clamp(strength, 0, 10)"),
				("clamp(-level, 0, 10)", 0, "clamp(-level, 0, 10)"),
				("round(2.5) + round(-2.5)", 0, "round(2.5) + round(-2.5)"),
				("round(level / 2)", 3, "round(level / 2)"),
				("floor(2.9) + ceil(2.1)", 5, "floor(2.9) + ceil(2.1)"),
				("abs(-4) + sqrt(9)", 7, "abs(-4) + sqrt(9)"),
				("pow(2, level)", 32, "pow(2, level)"),
				("price_of(level, 1 + 1)", 52, "price_of(level, 1 + 1)"),
			]
		);

		Formula.Parse("strength + level * strength", Schema).Names.ShouldBe(["strength", "level"]);
	}

	[Fact]
	public void Errors()
	{
		Cases.Each(
			(string text, string expected) =>
			{
				Formula
					.TryParse(
						text,
						Schema,
						out Formula? formula,
						out IReadOnlyList<FormulaError> errors,
						"sword"
					)
					.ShouldBeFalse();

				formula.ShouldBeNull();
				string.Join(" | ", errors).ShouldBe(expected);
			},
			[
				(
					"",
					"sword:1: error F001: the formula is empty; write something like 10 + level * 2"
				),
				(
					"10 +",
					"sword:5: error F001: the formula is incomplete; a number or name was expected"
				),
				("10 level", "sword:4: error F001: unexpected \"level\" in the formula"),
				("10 % 3", "sword:4: error F001: unexpected \"%\" in the formula"),
				("2 * (level + 1", "sword:5: error F001: missing ) to close the bracket"),
				("level)", "sword:6: error F001: unexpected \")\" in the formula"),
				("max(1, )", "sword:8: error F001: unexpected \")\" in the formula"),
				("(level 2)", "sword:8: error F001: unexpected \"2\" in the formula"),
				(new string('9', 400), "sword:1: error F001: the number is too large"),
				("round()", "sword:1: error F004: function round takes 1 argument but got 0"),
				("levle * 2", "sword:1: error F002: unknown name levle. Did you mean level?"),
				(
					"levle + strenght",
					"sword:1: error F002: unknown name levle. Did you mean level? | sword:9: error F002: unknown name strenght. Did you mean strength?"
				),
				("rond(level)", "sword:1: error F003: unknown function rond. Did you mean round?"),
				(
					"round(level, 2)",
					"sword:1: error F004: function round takes 1 argument but got 2"
				),
				(
					"min(level)",
					"sword:1: error F004: function min takes at least 2 arguments but got 1"
				),
				(
					"round + 1",
					"sword:1: error F004: round is a function; write its arguments in brackets after it"
				),
				("level / 0", "sword:7: error F006: a number cannot be divided by 0"),
				(
					new string('(', 30) + "1",
					"sword:25: error F005: brackets are nested more than 24 levels deep"
				),
				(
					string.Join("+", Enumerable.Repeat("1", 501)),
					"sword:1001: error F005: the formula has more than 500 parts; split it up"
				),
			]
		);

		Should
			.Throw<FormulaException>(() => Formula.Parse("levle", Schema))
			.Errors.ShouldHaveSingleItem()
			.Position.ShouldBe(0);
	}

	[Fact]
	public void Value_RefusesMissingNumbersAndResultsThatAreNotFinite()
	{
		Formula damage = Formula.Parse("strength / zero", Schema);

		Should
			.Throw<ArgumentException>(() =>
				damage.Value(new FormulaValues(Schema).Set("strength", 1))
			)
			.Message.ShouldStartWith("zero is not set, and strength / zero reads it.");
		Should
			.Throw<ArithmeticException>(() => damage.Value(Values()))
			.Message.ShouldBe("strength / zero has no finite result with strength = 14, zero = 0.");
		damage.TryValue(Values(), out double none).ShouldBeFalse();
		none.ShouldBe(0);
		damage.TryValue(Values().Set("zero", 2), out double half).ShouldBeTrue();
		half.ShouldBe(7);
		Should.Throw<ArgumentException>(() => damage.Value(Values().Clear()));
		Should.Throw<ArgumentException>(() =>
			damage.Value(new FormulaValues(new FormulaSchema().Number("strength").Number("zero")))
		);
	}

	[Fact]
	public void SchemaAndValues_RefuseBadNamesAndNumbers() =>
		Cases.Each(
			(Action call) => Should.Throw<ArgumentException>(call),
			[
				() => new FormulaSchema().Number("max"),
				() => new FormulaSchema().Number("2nd"),
				() => new FormulaSchema().Number("a").Number("a"),
				() => new FormulaSchema().Number("a").Function("a", 1, args => args[0]),
				() => new FormulaSchema().Function("a", 1, args => args[0]).Number("a"),
				() => new FormulaSchema().Function("min", 1, args => args[0]),
				() => new FormulaSchema().Function("a", 0, _ => 1),
				() => Values().Set("levle", 1),
				() => Values().Set("level", 0),
				() => Values().Set("strength", double.NaN),
			]
		);

	[Fact]
	public void RandomFormulas_MatchASimpleCalculationAndKeepTheirMeaningInNormalForm() =>
		Cases.Each(
			(int seed) =>
			{
				(string text, double expected) = Random(Seed.From("formula").At(seed).Dice(), 4);
				Formula formula = Formula.Parse(text, Schema);
				Formula again = Formula.Parse(formula.ToString(), Schema);

				formula.Value(Values()).ShouldBe(expected, text);
				again.Value(Values()).ShouldBe(expected, text);
				again.ToString().ShouldBe(formula.ToString());
			},
			[.. Enumerable.Range(0, 100)]
		);

	private static (string Text, double Value) Random(Dice dice, int depth)
	{
		if (depth == 0 || dice.Chance(0.2))
		{
			int number = dice.Range(1, 10);

			return dice.Chance(0.3)
				? ("level", 5)
				: (number.ToString(CultureInfo.InvariantCulture), number);
		}

		(string left, double a) = Random(dice, depth - 1);
		(string right, double b) = Random(dice, depth - 1);

		return dice.Range(0, 5) switch
		{
			0 => ($"({left}+{right})", a + b),
			1 => ($"({left} - {right})", a - b),
			2 => ($"({left} * {right})", a * b),
			3 when b != 0 => ($"({left} / {right})", a / b),
			_ => ($"-({left})", -a),
		};
	}

	private static FormulaValues Values() =>
		new FormulaValues(Schema).Set("level", 5).Set("strength", 14).Set("zero", 0);
}
