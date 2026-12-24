using System.Globalization;
using Auxil.Language;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests for the clean-up applied to rendered text.</summary>
public sealed class TemplateTidyTests
{
	[Fact]
	public void Render()
	{
		Cases.Each(
			(string text, string expected) => TemplateKit.Render(text).ShouldBe(expected),
			[
				("a   b", "A b"),
				("  padded  ", "Padded"),
				("hello ,world", "Hello,world"),
				("hello , world .", "Hello, world."),
				("wow !?", "Wow!?"),
				("a ; b : c", "A; b: c"),
				("a,, b", "A, b"),
				("a , , b", "A, b"),
				("a, .", "A."),
				("a,.", "A."),
				("a , !", "A!"),
				("wait...", "Wait..."),
				("a , ... b", "A... B"),
				("( hi )", "(Hi)"),
				("a ( hi ) b", "A (hi) b"),
				("[[ hi ]]", "[Hi]"),
				("{{ hi }}", "{Hi}"),
				("say \" hi \" now", "Say \"hi\" now"),
				("\"hello\" she said", "\"Hello\" she said"),
				("“ hi ”", "“Hi”"),
				("don't stop", "Don't stop"),
				("1st place", "1st place"),
				("(hello)", "(Hello)"),
				("élan", "Élan"),
				("😀 hello", "😀 Hello"),
				("😀 é", "😀 É"),
				("Hello, 日本語 😀!", "Hello, 日本語 😀!"),
				("line one\nline two", "Line one\nLine two"),
				("", ""),
				("   ", ""),
				("it ends. then more! and more? yes", "It ends. Then more! And more? Yes"),
				("hello. mr. smith waves. bye", "Hello. Mr. smith waves. Bye"),
				("\"Hi.\" she said. \"yes\"", "\"Hi.\" She said. \"Yes\""),
			]
		);

		TemplateKit
			.Render("Hello [{target.obj}] , there [{name}] .", values => values.Set("name", ""))
			.ShouldBe("Hello her, there.");
		TemplateKit
			.Render("[{name} ]says hi[ to {target}]!", values =>
				values.Set("name", "").Set("target", "")
			)
			.ShouldBe("Says hi!");
		TemplateKit
			.Render("{name} said{target}.", values =>
				values.Set("name", "jory").Set("target", " , you")
			)
			.ShouldBe("Jory said, you.");
		RenderWith(TemplateTidy.None, "  hello ,  world .  ").ShouldBe("  hello ,  world .  ");
		RenderWith(new TemplateTidy { CollapseSpaces = false }, "hello  world")
			.ShouldBe("Hello  world");

		TemplateSchema schema = new TemplateSchema(Languages.Japanese).Text("name");
		TemplateValues values2 = new TemplateValues(schema).Set("name", "マレン");

		Template.Parse("{name}は笑った。", schema).Render(values2).ShouldBe("マレンは笑った。");

		RenderWith(new TemplateTidy { CapitalizeSentences = false }, "hello ,  world")
			.ShouldBe("hello, world");
		RenderWith(new TemplateTidy { Trim = false }, " hello ").ShouldBe(" Hello ");
		RenderWith(new TemplateTidy { TightPunctuation = false }, "hello , world")
			.ShouldBe("Hello , world");
		RenderWith(new TemplateTidy { TightBrackets = false }, "( hi )").ShouldBe("( Hi )");
		RenderWith(new TemplateTidy { CollapseCommas = false }, "a,, b").ShouldBe("A,, b");

		TemplateSchema schema2 = TemplateKit.Schema();
		Template template = Template.Parse("ice", schema2);
		CultureInfo before = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

		try
		{
			template.Render(TemplateKit.Values(schema2)).ShouldBe("Ice");
		}
		finally
		{
			CultureInfo.CurrentCulture = before;
		}

		string text2 = string.Concat(Enumerable.Repeat("word  , ", 400));

		TemplateKit.Render(text2).ShouldStartWith("Word, word, word,");
	}

	[Fact]
	public void Tidy_CanBeChangedOnTheTemplate()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("hello ,", schema);
		template.Tidy = TemplateTidy.None;

		template.Render(TemplateKit.Values(schema)).ShouldBe("hello ,");
	}

	private static string RenderWith(TemplateTidy tidy, string text)
	{
		TemplateSchema schema = TemplateKit.Schema().WithTidy(tidy);

		return Template.Parse(text, schema).Render(TemplateKit.Values(schema));
	}
}
