using Auxil.Conditions;

namespace Auxil.Tests.Conditions;

/// <summary>Tests the errors a standalone condition reports.</summary>
public sealed class ConditionErrorTests
{
	[Fact]
	public void Parse()
	{
		Cases.Each(
			(string text, string code) => ConditionKit.First(text).Code.ShouldBe(code),
			[
				("", "R001"),
				("   ", "R001"),
				("busy and", "R001"),
				("busy ) tired", "R001"),
				("tie in friend", "R001"),
				("tie in [friend", "R001"),
				("knows(rumour", "R001"),
				("hungr > 1", "R004"),
				("hunger == \"high\"", "R002"),
				("name > \"a\"", "R002"),
				("tie == \"lvoer\"", "R003"),
				("tie in [friend, lvoer]", "R003"),
				("hunger in [friend]", "R002"),
				("tie in [1, 2]", "R002"),
				("busy in [true]", "R002"),
				("hunger", "R002"),
				("knowz(rumour)", "R006"),
				("knows()", "R007"),
				("knows(rumour, secret)", "R007"),
				("knows(rumuor)", "R003"),
				("richer_than(\"a\")", "R007"),
				("richer_than(busy)", "R007"),
				("both(busy, gold)", "R007"),
				("both(busy, nope)", "R004"),
			]
		);

		ConditionKit.First("hungr > 1").Message.ShouldContain("Did you mean hunger?");
		ConditionKit
			.First("knowz(rumour)")
			.Message.ShouldBe("unknown function knowz. Did you mean knows?");
		ConditionKit.First("knows(rumuor)").Message.ShouldContain("Did you mean \"rumour\"?");

		ConditionError error = ConditionKit.First("both(busy, gold)");

		error.Code.ShouldBe("R007");
		error.Position.ShouldBe(11);
		error.Message.ShouldContain("argument 2 of both");
		error.Message.ShouldContain("gold is a number");

		ConditionError error2 = ConditionKit.First("knows(rumour, secret)");

		error2.Code.ShouldBe("R007");
		error2.Position.ShouldBe(0);
		error2.Message.ShouldContain("knows takes 1 argument but got 2");

		Should
			.Throw<ConditionException>(() =>
				Condition.Parse("busy and hungr > 1", ConditionKit.Schema(), "rule 7")
			)
			.Message.ShouldStartWith("rule 7:10: error R004");

		Cases.Each(
			(string text, string[] codes) =>
				Should
					.Throw<ConditionException>(() => Condition.Parse(text, ConditionKit.Schema()))
					.Errors.Select(error3 => error3.Code)
					.ShouldBe(codes),
			[
				("hungr > 1 and knowz(rumour)", ["R004", "R006"]),
				("hungr > 1 and busyy", ["R004", "R004"]),
				("tie == \"lvoer\" and tirde", ["R003", "R004"]),
				("tie in [friend, lvoer] or knows(rumuor)", ["R003", "R003"]),
				("not hungr and both(busy, nope)", ["R004", "R004"]),
				("knowz(rumour) and richer_than(gld)", ["R006", "R004"]),
				("hungr > 1 and", ["R004", "R001"]),
			]
		);

		Cases.Each(
			(string text) =>
				Should
					.Throw<ConditionException>(() => Condition.Parse(text, ConditionKit.Schema()))
					.Errors.Select(error3 => error3.Code)
					.ShouldBe(["R001"]),
			["busy ) hungr", "busy and and hungr"]
		);

		Cases.Each(
			(string text) =>
				Should
					.Throw<ConditionException>(() => Condition.Parse(text, ConditionKit.Schema()))
					.Errors.Select(error3 => error3.Code)
					.ShouldBe(["R004"]),
			["hungr == \"high\"", "not hungr", "hungr in [friend]", "gold > hungr"]
		);

		ConditionKit
			.First(new string('(', 40) + "busy" + new string(')', 40))
			.Code.ShouldBe("R005");
	}

	[Fact]
	public void Schema_RejectsDuplicateAndReservedNames()
	{
		ConditionSchema schema = new ConditionSchema().Flag("busy");

		Should.Throw<ArgumentException>(() => schema.Flag("busy"));
		Should.Throw<ArgumentException>(() => schema.Number("in"));
		Should.Throw<ArgumentException>(() => schema.Function("busy", (_, _) => true));
		Should.Throw<ArgumentException>(() => schema.OneOf("empty"));
		Should.Throw<ArgumentException>(() => ConditionArg.OneOf());
	}

	[Fact]
	public void Values_RejectBadSettings()
	{
		ConditionValues values = new(ConditionKit.Schema());

		Should.Throw<ArgumentException>(() => values.Set("nope", true));
		Should.Throw<ArgumentException>(() => values.Set("busy", 1.0));
		Should.Throw<ArgumentException>(() => values.Set("tie", "enemy"));
		Should.Throw<ArgumentOutOfRangeException>(() => values.Set("hunger", 2.0));
	}
}
