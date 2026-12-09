using Auxil.Conditions;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests condition functions and <c>in</c> lists inside template <c>{if}</c> conditions.</summary>
public sealed class TemplateFunctionTests
{
	private static TemplateSchema Schema() =>
		TemplateKit
			.Schema()
			.Function(
				"knows",
				static (values, arguments) =>
					arguments[0].Text == "rumour" && values.GetNumber("level") > 2,
				ConditionArg.OneOf("rumour", "secret")
			);

	private static string Render(string text, double level)
	{
		TemplateSchema schema = Schema();
		TemplateValues values = TemplateKit.Values(schema).Set("level", level);

		return Template.Parse(text, schema).Render(values);
	}

	[Theory]
	[InlineData(3, "Heard it")]
	[InlineData(1, "No idea")]
	public void Render_CallsAFunction(double level, string expected) =>
		Render("{if knows(rumour)}heard it{else}no idea{end}", level).ShouldBe(expected);

	[Theory]
	[InlineData("{if tie in [friend, lover]}close{else}far{end}", "Close")]
	[InlineData("{if tie not in [friend, lover]}far{else}close{end}", "Close")]
	[InlineData("{if level in [1, 3]}odd{else}other{end}", "Odd")]
	public void Render_ChecksListMembership(string text, string expected) =>
		TemplateKit.Render(text).ShouldBe(expected);

	[Fact]
	public void Parse_ReportsAnUnknownFunction() =>
		Should
			.Throw<TemplateException>(() => Template.Parse("{if knowz(rumour)}x{end}", Schema()))
			.Errors[0]
			.Code.ShouldBe("T043");

	[Fact]
	public void Parse_ReportsAWrongFunctionArgument() =>
		Should
			.Throw<TemplateException>(() => Template.Parse("{if knows(gossip)}x{end}", Schema()))
			.Errors[0]
			.Code.ShouldBe("T021");

	[Fact]
	public void Parse_ReportsTheArgumentCount() =>
		Should
			.Throw<TemplateException>(() => Template.Parse("{if knows()}x{end}", Schema()))
			.Errors[0]
			.Code.ShouldBe("T044");

	[Fact]
	public void Function_CannotShareASlotName() =>
		Should.Throw<ArgumentException>(() =>
			TemplateKit.Schema().Function("tired", (_, _) => true)
		);
}
