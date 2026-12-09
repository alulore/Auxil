using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests for optional [ ] parts.</summary>
public sealed class TemplateOptionalTests
{
	[Theory]
	[InlineData("Hello[ {name}]", "Jory", "Hello Jory")]
	[InlineData("Hello[ {name}]", "", "Hello")]
	[InlineData("[{name}, ]hello", "Jory", "Jory, hello")]
	[InlineData("[{name}, ]hello", "", "Hello")]
	[InlineData("Hi[ {name.upper}]", "", "Hi")]
	[InlineData("Hi[ and {name.suffix(target)}]", "Jory", "Hi and JoryMaren")]
	public void Render_OptionalIsKeptOnlyWhenEverySlotHasAValue(
		string text,
		string name,
		string expected
	) => TemplateKit.Render(text, values => values.Set("name", name)).ShouldBe(expected);

	[Theory]
	[InlineData("her", "A b Jory her")]
	[InlineData("", "A")]
	public void Render_NestedOptionalNeedsEverySlotInside(string obj, string expected) =>
		TemplateKit
			.Render("a[ b {name}[ {target.obj}]]", values =>
				values.SetProperty("target", "obj", obj)
			)
			.ShouldBe(expected);

	[Fact]
	public void Render_PropertyValueDecidesNotTheSlot() =>
		TemplateKit
			.Render("Hi[ {target.obj}]", values => values.SetProperty("target", "obj", ""))
			.ShouldBe("Hi");

	[Fact]
	public void Render_OptionalArgumentSlotCounts() =>
		TemplateKit
			.Render("Hi[ {name.suffix(target)}]", values => values.Set("target", ""))
			.ShouldBe("Hi");

	[Fact]
	public void Render_UnsetNumberDropsTheOptional()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("Mood[ {mood}]", schema);

		template.Render(new TemplateValues(schema)).ShouldBe("Mood");
	}

	[Fact]
	public void Render_ConditionInsideOptionalStillNeedsItsSlots() =>
		TemplateKit
			.Render("Hi[{if tired} {name}{end}]", values => values.Set("name", ""))
			.ShouldBe("Hi");
}
