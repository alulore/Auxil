using System.Globalization;
using Auxil.Language;
using Auxil.Templates;

namespace Auxil.Tests.Templates;

/// <summary>Tests for the clean-up applied to rendered text.</summary>
public sealed class TemplateTidyTests
{
	[Theory]
	[InlineData("a   b", "A b")]
	[InlineData("  padded  ", "Padded")]
	[InlineData("hello ,world", "Hello,world")]
	[InlineData("hello , world .", "Hello, world.")]
	[InlineData("wow !?", "Wow!?")]
	[InlineData("a ; b : c", "A; b: c")]
	[InlineData("a,, b", "A, b")]
	[InlineData("a , , b", "A, b")]
	[InlineData("a, .", "A.")]
	[InlineData("a,.", "A.")]
	[InlineData("a , !", "A!")]
	[InlineData("wait...", "Wait...")]
	[InlineData("a , ... b", "A... B")]
	[InlineData("( hi )", "(Hi)")]
	[InlineData("a ( hi ) b", "A (hi) b")]
	[InlineData("[[ hi ]]", "[Hi]")]
	[InlineData("{{ hi }}", "{Hi}")]
	[InlineData("say \" hi \" now", "Say \"hi\" now")]
	[InlineData("\"hello\" she said", "\"Hello\" she said")]
	[InlineData("“ hi ”", "“Hi”")]
	[InlineData("don't stop", "Don't stop")]
	[InlineData("1st place", "1st place")]
	[InlineData("(hello)", "(Hello)")]
	[InlineData("élan", "Élan")]
	[InlineData("😀 hello", "😀 Hello")]
	[InlineData("😀 é", "😀 É")]
	[InlineData("Hello, 日本語 😀!", "Hello, 日本語 😀!")]
	[InlineData("line one\nline two", "Line one\nLine two")]
	[InlineData("", "")]
	[InlineData("   ", "")]
	public void Render_TidiesLiteralText(string text, string expected) =>
		TemplateKit.Render(text).ShouldBe(expected);

	[Fact]
	public void Render_DroppedOptionalLeavesCleanText() =>
		TemplateKit
			.Render("Hello [{target.obj}] , there [{name}] .", values => values.Set("name", ""))
			.ShouldBe("Hello her, there.");

	[Fact]
	public void Render_DroppedOptionalsAtBothEndsLeaveTheRest() =>
		TemplateKit
			.Render("[{name} ]says hi[ to {target}]!", values =>
				values.Set("name", "").Set("target", "")
			)
			.ShouldBe("Says hi!");

	[Fact]
	public void Render_SlotValuesAreTidiedToo() =>
		TemplateKit
			.Render("{name} said{target}.", values =>
				values.Set("name", "jory").Set("target", " , you")
			)
			.ShouldBe("Jory said, you.");

	[Fact]
	public void Render_NoneKeepsTheTextAsItIs() =>
		RenderWith(TemplateTidy.None, "  hello ,  world .  ").ShouldBe("  hello ,  world .  ");

	[Theory]
	[InlineData("hello  world", "Hello  world")]
	public void Render_CollapseSpacesCanBeSwitchedOff(string text, string expected) =>
		RenderWith(new TemplateTidy { CollapseSpaces = false }, text).ShouldBe(expected);

	[Theory]
	[InlineData("it ends. then more! and more? yes", "It ends. Then more! And more? Yes")]
	[InlineData("hello. mr. smith waves. bye", "Hello. Mr. smith waves. Bye")]
	[InlineData("\"Hi.\" she said. \"yes\"", "\"Hi.\" She said. \"Yes\"")]
	public void Render_EverySentenceStartsWithACapital(string text, string expected) =>
		TemplateKit.Render(text).ShouldBe(expected);

	[Fact]
	public void Render_CaselessLanguagesAreLeftAlone()
	{
		TemplateSchema schema = new TemplateSchema(Languages.Japanese).Text("name");
		TemplateValues values = new TemplateValues(schema).Set("name", "マレン");

		Template.Parse("{name}は笑った。", schema).Render(values).ShouldBe("マレンは笑った。");
	}

	[Fact]
	public void Render_CapitalizeCanBeSwitchedOff() =>
		RenderWith(new TemplateTidy { CapitalizeSentences = false }, "hello ,  world")
			.ShouldBe("hello, world");

	[Fact]
	public void Render_TrimCanBeSwitchedOff() =>
		RenderWith(new TemplateTidy { Trim = false }, " hello ").ShouldBe(" Hello ");

	[Fact]
	public void Render_TightPunctuationCanBeSwitchedOff() =>
		RenderWith(new TemplateTidy { TightPunctuation = false }, "hello , world")
			.ShouldBe("Hello , world");

	[Fact]
	public void Render_TightBracketsCanBeSwitchedOff() =>
		RenderWith(new TemplateTidy { TightBrackets = false }, "( hi )").ShouldBe("( Hi )");

	[Fact]
	public void Render_CollapseCommasCanBeSwitchedOff() =>
		RenderWith(new TemplateTidy { CollapseCommas = false }, "a,, b").ShouldBe("A,, b");

	[Fact]
	public void Tidy_CanBeChangedOnTheTemplate()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("hello ,", schema);
		template.Tidy = TemplateTidy.None;

		template.Render(TemplateKit.Values(schema)).ShouldBe("hello ,");
	}

	[Fact]
	public void Render_TidyIgnoresTheCurrentCulture()
	{
		TemplateSchema schema = TemplateKit.Schema();
		Template template = Template.Parse("ice", schema);
		CultureInfo before = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

		try
		{
			template.Render(TemplateKit.Values(schema)).ShouldBe("Ice");
		}
		finally
		{
			CultureInfo.CurrentCulture = before;
		}
	}

	[Fact]
	public void Render_LongTextIsTidiedToo()
	{
		string text = string.Concat(Enumerable.Repeat("word  , ", 400));

		TemplateKit.Render(text).ShouldStartWith("Word, word, word,");
	}

	private static string RenderWith(TemplateTidy tidy, string text)
	{
		TemplateSchema schema = TemplateKit.Schema().WithTidy(tidy);

		return Template.Parse(text, schema).Render(TemplateKit.Values(schema));
	}
}
