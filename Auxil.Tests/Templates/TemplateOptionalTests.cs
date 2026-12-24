using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests for optional [ ] parts.</summary>
public sealed class TemplateOptionalTests
{
	[Fact]
	public void Render()
	{
		Cases.Each(
			(string text, string name, string expected) =>
				TemplateKit.Render(text, values => values.Set("name", name)).ShouldBe(expected),
			[
				("Hello[ {name}]", "Jory", "Hello Jory"),
				("Hello[ {name}]", "", "Hello"),
				("[{name}, ]hello", "Jory", "Jory, hello"),
				("[{name}, ]hello", "", "Hello"),
				("Hi[ {name.upper}]", "", "Hi"),
				("Hi[ and {name.suffix(target)}]", "Jory", "Hi and JoryMaren"),
			]
		);

		Cases.Each(
			(string obj, string expected) =>
				TemplateKit
					.Render("a[ b {name}[ {target.obj}]]", values =>
						values.SetProperty("target", "obj", obj)
					)
					.ShouldBe(expected),
			[("her", "A b Jory her"), ("", "A")]
		);

		TemplateKit
			.Render("Hi[ {target.obj}]", values => values.SetProperty("target", "obj", ""))
			.ShouldBe("Hi");
		TemplateKit
			.Render("Hi[ {name.suffix(target)}]", values => values.Set("target", ""))
			.ShouldBe("Hi");

		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("Mood[ {mood}]", schema);

		template.Render(new TemplateValues(schema)).ShouldBe("Mood");

		TemplateKit
			.Render("Hi[{if tired} {name}{end}]", values => values.Set("name", ""))
			.ShouldBe("Hi");
	}
}
