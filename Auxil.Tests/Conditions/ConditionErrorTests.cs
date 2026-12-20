using Auxil.Conditions;

namespace Auxil.Tests.Conditions;

/// <summary>Tests the errors a standalone condition reports.</summary>
public sealed class ConditionErrorTests
{
	[Theory]
	[InlineData("", "R001")]
	[InlineData("   ", "R001")]
	[InlineData("busy and", "R001")]
	[InlineData("busy ) tired", "R001")]
	[InlineData("tie in friend", "R001")]
	[InlineData("tie in [friend", "R001")]
	[InlineData("knows(rumour", "R001")]
	[InlineData("hungr > 1", "R004")]
	[InlineData("hunger == \"high\"", "R002")]
	[InlineData("name > \"a\"", "R002")]
	[InlineData("tie == \"lvoer\"", "R003")]
	[InlineData("tie in [friend, lvoer]", "R003")]
	[InlineData("hunger in [friend]", "R002")]
	[InlineData("tie in [1, 2]", "R002")]
	[InlineData("busy in [true]", "R002")]
	[InlineData("hunger", "R002")]
	[InlineData("knowz(rumour)", "R006")]
	[InlineData("knows()", "R007")]
	[InlineData("knows(rumour, secret)", "R007")]
	[InlineData("knows(rumuor)", "R003")]
	[InlineData("richer_than(\"a\")", "R007")]
	[InlineData("richer_than(busy)", "R007")]
	[InlineData("both(busy, gold)", "R007")]
	[InlineData("both(busy, nope)", "R004")]
	public void Parse_ReportsTheRightCode(string text, string code) =>
		ConditionKit.First(text).Code.ShouldBe(code);

	[Fact]
	public void Parse_SuggestsASlot() =>
		ConditionKit.First("hungr > 1").Message.ShouldContain("Did you mean hunger?");

	[Fact]
	public void Parse_SuggestsAFunction() =>
		ConditionKit
			.First("knowz(rumour)")
			.Message.ShouldBe("unknown function knowz. Did you mean knows?");

	[Fact]
	public void Parse_SuggestsAOneOfArgument() =>
		ConditionKit.First("knows(rumuor)").Message.ShouldContain("Did you mean \"rumour\"?");

	[Fact]
	public void Parse_SaysWhichArgumentIsWrong()
	{
		ConditionError error = ConditionKit.First("both(busy, gold)");

		error.Code.ShouldBe("R007");
		error.Position.ShouldBe(11);
		error.Message.ShouldContain("argument 2 of both");
		error.Message.ShouldContain("gold is a number");
	}

	[Fact]
	public void Parse_ReportsTheArgumentCount()
	{
		ConditionError error = ConditionKit.First("knows(rumour, secret)");

		error.Code.ShouldBe("R007");
		error.Position.ShouldBe(0);
		error.Message.ShouldContain("knows takes 1 argument but got 2");
	}

	[Fact]
	public void Parse_LocatesTheErrorAndUsesTheSource() =>
		Should
			.Throw<ConditionException>(() =>
				Condition.Parse("busy and hungr > 1", ConditionKit.Schema(), "rule 7")
			)
			.Message.ShouldStartWith("rule 7:10: error R004");

	[Theory]
	[InlineData("hungr > 1 and knowz(rumour)", new[] { "R004", "R006" })]
	[InlineData("hungr > 1 and busyy", new[] { "R004", "R004" })]
	[InlineData("tie == \"lvoer\" and tirde", new[] { "R003", "R004" })]
	[InlineData("tie in [friend, lvoer] or knows(rumuor)", new[] { "R003", "R003" })]
	[InlineData("not hungr and both(busy, nope)", new[] { "R004", "R004" })]
	[InlineData("knowz(rumour) and richer_than(gld)", new[] { "R006", "R004" })]
	[InlineData("hungr > 1 and", new[] { "R004", "R001" })]
	public void Parse_ReportsEveryUnknownNameAndThenTheFirstSyntaxError(
		string text,
		string[] codes
	) =>
		Should
			.Throw<ConditionException>(() => Condition.Parse(text, ConditionKit.Schema()))
			.Errors.Select(error => error.Code)
			.ShouldBe(codes);

	[Theory]
	[InlineData("busy ) hungr")]
	[InlineData("busy and and hungr")]
	public void Parse_StopsAtTheFirstSyntaxError(string text) =>
		Should
			.Throw<ConditionException>(() => Condition.Parse(text, ConditionKit.Schema()))
			.Errors.Select(error => error.Code)
			.ShouldBe(["R001"]);

	[Theory]
	[InlineData("hungr == \"high\"")]
	[InlineData("not hungr")]
	[InlineData("hungr in [friend]")]
	[InlineData("gold > hungr")]
	public void Parse_AnUnknownNameCausesNoFurtherErrors(string text) =>
		Should
			.Throw<ConditionException>(() => Condition.Parse(text, ConditionKit.Schema()))
			.Errors.Select(error => error.Code)
			.ShouldBe(["R004"]);

	[Fact]
	public void Parse_RejectsTooDeepNesting() =>
		ConditionKit
			.First(new string('(', 40) + "busy" + new string(')', 40))
			.Code.ShouldBe("R005");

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
