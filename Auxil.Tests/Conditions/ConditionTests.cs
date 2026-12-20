using Auxil.Conditions;

namespace Auxil.Tests.Conditions;

/// <summary>Tests parsing and checking standalone conditions.</summary>
public sealed class ConditionTests
{
	[Theory]
	[InlineData("busy", true)]
	[InlineData("not busy", false)]
	[InlineData("hunger > 0.6 and not busy and knows(rumour)", false)]
	[InlineData("hunger > 0.6 and busy and knows(rumour)", true)]
	[InlineData("hunger > 0.6 or tired", true)]
	[InlineData("hunger >= 0.7 and hunger < 0.8", true)]
	[InlineData("hunger > gold", false)]
	[InlineData("tie == \"lover\"", true)]
	[InlineData("tie != \"lover\"", false)]
	[InlineData("tie in [friend, lover]", true)]
	[InlineData("tie not in [friend, lover]", false)]
	[InlineData("tie in (\"none\")", false)]
	[InlineData("gold in [1, 5, 10]", true)]
	[InlineData("gold not in [1, 5]", false)]
	[InlineData("name in [\"Maren\", \"Bo\"]", true)]
	[InlineData("name == \"Maren\"", true)]
	[InlineData("richer_than(4)", true)]
	[InlineData("richer_than(gold)", false)]
	[InlineData("named(\"Maren\")", true)]
	[InlineData("named(name)", true)]
	[InlineData("both(busy, tired)", false)]
	[InlineData("(busy or tired) and not (gold < 1)", true)]
	[InlineData("true and not false", true)]
	public void Check_ReturnsTheResult(string text, bool expected) =>
		ConditionKit
			.Check(text, values =>
				values
					.Set("busy", true)
					.Set("tired", false)
					.Set("hunger", 0.7)
					.Set("gold", 5)
					.Set("name", "Maren")
					.Set("tie", "lover")
			)
			.ShouldBe(expected);

	[Fact]
	public void Check_UnsetNumberMatchesNothing() =>
		ConditionKit.Check("hunger > 0.1 or hunger <= 0.1", _ => { }).ShouldBeFalse();

	[Fact]
	public void Check_AndStopsAtTheFirstFalseClause()
	{
		int calls = 0;
		ConditionSchema schema = new ConditionSchema()
			.Flag("busy")
			.Function("counted", (_, _) =>
			{
				calls++;

				return true;
			});
		ConditionValues values = new(schema);

		Condition.Parse("busy and counted()", schema).Check(values).ShouldBeFalse();
		calls.ShouldBe(0);
	}

	[Fact]
	public void Check_OrStopsAtTheFirstTrueClause()
	{
		int calls = 0;
		ConditionSchema schema = new ConditionSchema()
			.Flag("busy")
			.Function("counted", (_, _) =>
			{
				calls++;

				return true;
			});
		ConditionValues values = new ConditionValues(schema).Set("busy", true);

		Condition.Parse("busy or counted()", schema).Check(values).ShouldBeTrue();
		calls.ShouldBe(0);
	}

	[Fact]
	public void Check_RunsFromManyThreadsWithTheirOwnValues()
	{
		ConditionSchema schema = ConditionKit.Schema();
		Condition rule = Condition.Parse("gold > 3 and knows(rumour)", schema);

		bool[] results = Enumerable
			.Range(0, 64)
			.AsParallel()
			.WithDegreeOfParallelism(4)
			.Select(index =>
				rule.Check(new ConditionValues(schema).Set("gold", index).Set("busy", true))
			)
			.ToArray();

		results.Count(result => result).ShouldBe(60);
	}

	[Theory]
	[InlineData(
		"hunger>0.6 and not busy and knows(rumour)",
		"hunger > 0.6 and not busy and knows(rumour)"
	)]
	[InlineData("(busy or tired) and busy", "(busy or tired) and busy")]
	[InlineData("tie in [friend,lover]", "tie in [\"friend\", \"lover\"]")]
	[InlineData("not (busy and tired)", "not (busy and tired)")]
	[InlineData("tie not in [friend, lover]", "tie not in [\"friend\", \"lover\"]")]
	[InlineData("not (tie in [friend] and busy)", "not (tie in [\"friend\"] and busy)")]
	[InlineData("named(\"x\") or richer_than(2.5)", "named(\"x\") or richer_than(2.5)")]
	public void ToString_IsNormalForm(string text, string expected) =>
		Condition.Parse(text, ConditionKit.Schema()).ToString().ShouldBe(expected);

	[Fact]
	public void Names_ListsSlotsAndFunctionsOnceInOrder() =>
		Condition
			.Parse("hunger > 0.6 and not busy and knows(rumour) and busy", ConditionKit.Schema())
			.Names.ShouldBe(["hunger", "busy", "knows"]);

	[Fact]
	public void Names_IncludesFunctionArgumentSlots() =>
		Condition
			.Parse("both(busy, tired) or hunger > gold", ConditionKit.Schema())
			.Names.ShouldBe(["both", "busy", "tired", "hunger", "gold"]);

	[Fact]
	public void TryParse_ReportsErrorsWithoutThrowing()
	{
		bool parsed = Condition.TryParse(
			"hunger >",
			ConditionKit.Schema(),
			out Condition? condition,
			out IReadOnlyList<ConditionError> errors
		);

		parsed.ShouldBeFalse();
		condition.ShouldBeNull();
		errors.Single().Code.ShouldBe("R001");
	}

	[Fact]
	public void Check_RejectsValuesFromAnotherSchema() =>
		Should
			.Throw<ArgumentException>(() =>
				Condition
					.Parse("busy", ConditionKit.Schema())
					.Check(new ConditionValues(ConditionKit.Schema()))
			)
			.Message.ShouldContain("different schema");

	[Fact]
	public void Parse_ReadsAlwaysTrueAsAWarning() =>
		Condition
			.Parse("busy or not busy", ConditionKit.Schema())
			.Warnings.Single()
			.Code.ShouldBe("R010");

	[Fact]
	public void Parse_WarnsAboutAnImpossibleRange() =>
		Condition
			.Parse("hunger > 2", ConditionKit.Schema())
			.Warnings.Single()
			.Code.ShouldBe("R009");
}
