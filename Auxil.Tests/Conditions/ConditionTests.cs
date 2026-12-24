using Auxil.Conditions;

namespace Auxil.Tests.Conditions;

/// <summary>Tests parsing and checking standalone conditions.</summary>
public sealed class ConditionTests
{
	[Fact]
	public void Check()
	{
		Cases.Each(
			(string text, bool expected) =>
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
					.ShouldBe(expected),
			[
				("busy", true),
				("not busy", false),
				("hunger > 0.6 and not busy and knows(rumour)", false),
				("hunger > 0.6 and busy and knows(rumour)", true),
				("hunger > 0.6 or tired", true),
				("hunger >= 0.7 and hunger < 0.8", true),
				("hunger > gold", false),
				("tie == \"lover\"", true),
				("tie != \"lover\"", false),
				("tie in [friend, lover]", true),
				("tie not in [friend, lover]", false),
				("tie in (\"none\")", false),
				("gold in [1, 5, 10]", true),
				("gold not in [1, 5]", false),
				("name in [\"Maren\", \"Bo\"]", true),
				("name == \"Maren\"", true),
				("richer_than(4)", true),
				("richer_than(gold)", false),
				("named(\"Maren\")", true),
				("named(name)", true),
				("both(busy, tired)", false),
				("(busy or tired) and not (gold < 1)", true),
				("true and not false", true),
			]
		);

		ConditionKit.Check("hunger > 0.1 or hunger <= 0.1", _ => { }).ShouldBeFalse();

		int calls = 0;
		ConditionSchema schema = new ConditionSchema()
			.Flag("busy")
			.Function("counted", (_, _) =>
			{
				calls++;

				return true;
			});
		ConditionValues values2 = new(schema);

		Condition.Parse("busy and counted()", schema).Check(values2).ShouldBeFalse();
		calls.ShouldBe(0);

		int calls2 = 0;
		ConditionSchema schema2 = new ConditionSchema()
			.Flag("busy")
			.Function("counted", (_, _) =>
			{
				calls2++;

				return true;
			});
		ConditionValues values3 = new ConditionValues(schema2).Set("busy", true);

		Condition.Parse("busy or counted()", schema2).Check(values3).ShouldBeTrue();
		calls2.ShouldBe(0);

		ConditionSchema schema3 = ConditionKit.Schema();
		Condition rule = Condition.Parse("gold > 3 and knows(rumour)", schema3);

		bool[] results = Enumerable
			.Range(0, 64)
			.AsParallel()
			.WithDegreeOfParallelism(4)
			.Select(index =>
				rule.Check(new ConditionValues(schema3).Set("gold", index).Set("busy", true))
			)
			.ToArray();

		results.Count(result => result).ShouldBe(60);

		Should
			.Throw<ArgumentException>(() =>
				Condition
					.Parse("busy", ConditionKit.Schema())
					.Check(new ConditionValues(ConditionKit.Schema()))
			)
			.Message.ShouldContain("different schema");
	}

	[Fact]
	public void ToString_IsNormalForm() =>
		Cases.Each(
			(string text, string expected) =>
				Condition.Parse(text, ConditionKit.Schema()).ToString().ShouldBe(expected),
			[
				(
					"hunger>0.6 and not busy and knows(rumour)",
					"hunger > 0.6 and not busy and knows(rumour)"
				),
				("(busy or tired) and busy", "(busy or tired) and busy"),
				("tie in [friend,lover]", "tie in [\"friend\", \"lover\"]"),
				("not (busy and tired)", "not (busy and tired)"),
				("tie not in [friend, lover]", "tie not in [\"friend\", \"lover\"]"),
				("not (tie in [friend] and busy)", "not (tie in [\"friend\"] and busy)"),
				("named(\"x\") or richer_than(2.5)", "named(\"x\") or richer_than(2.5)"),
			]
		);

	[Fact]
	public void Names()
	{
		Condition
			.Parse("hunger > 0.6 and not busy and knows(rumour) and busy", ConditionKit.Schema())
			.Names.ShouldBe(["hunger", "busy", "knows"]);
		Condition
			.Parse("both(busy, tired) or hunger > gold", ConditionKit.Schema())
			.Names.ShouldBe(["both", "busy", "tired", "hunger", "gold"]);
	}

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
	public void Parse()
	{
		Condition
			.Parse("busy or not busy", ConditionKit.Schema())
			.Warnings.Single()
			.Code.ShouldBe("R010");
		Condition
			.Parse("hunger > 2", ConditionKit.Schema())
			.Warnings.Single()
			.Code.ShouldBe("R009");
	}
}
