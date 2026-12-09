using Auxil.Conditions;

namespace Auxil.Tests.Conditions;

internal static class ConditionKit
{
	internal static ConditionSchema Schema() =>
		new ConditionSchema()
			.Flag("busy")
			.Flag("tired")
			.Number("hunger", 0, 1)
			.Number("gold")
			.Number("mood", 0, 1)
			.Text("name")
			.OneOf("tie", "none", "friend", "lover")
			.Function(
				"knows",
				static (values, arguments) =>
					values.GetFlag("busy") == (arguments[0].Text == "rumour"),
				ConditionArg.OneOf("rumour", "secret")
			)
			.Function(
				"richer_than",
				static (values, arguments) => values.GetNumber("gold") > arguments[0].Number,
				ConditionArg.Number
			)
			.Function(
				"named",
				static (values, arguments) => values.GetText("name") == arguments[0].Text,
				ConditionArg.Text
			)
			.Function(
				"both",
				static (_, arguments) => arguments[0].Flag && arguments[1].Flag,
				ConditionArg.Flag,
				ConditionArg.Flag
			);

	internal static bool Check(string text, Action<ConditionValues> set)
	{
		ConditionSchema schema = Schema();
		ConditionValues values = new(schema);
		set(values);

		return Condition.Parse(text, schema).Check(values);
	}

	internal static ConditionError First(string text) =>
		Should.Throw<ConditionException>(() => Condition.Parse(text, Schema())).Errors[0];
}
