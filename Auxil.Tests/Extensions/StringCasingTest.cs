using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(StringExtensions))]
public sealed class StringCasingTest
{
	[Theory]
	[InlineData("hello", "hello", "Hello", "hello")]
	[InlineData("50times", "50_times", "50Times", "50Times")]
	[InlineData("test this", "test_this", "TestThis", "testThis")]
	[InlineData("HelloWorldABC", "hello_world_abc", "HelloWorldAbc", "helloWorldAbc")]
	[InlineData("helloWorldABC", "hello_world_abc", "HelloWorldAbc", "helloWorldAbc")]
	[InlineData("Hello-WorldABC123", "hello_world_abc_123", "HelloWorldAbc123", "helloWorldAbc123")]
	[InlineData("hello-worldABC123", "hello_world_abc_123", "HelloWorldAbc123", "helloWorldAbc123")]
	[InlineData("XMLHttpRequest", "xml_http_request", "XmlHttpRequest", "xmlHttpRequest")]
	[InlineData("HelloWorld", "hello_world", "HelloWorld", "helloWorld")]
	[InlineData("helloWorld", "hello_world", "HelloWorld", "helloWorld")]
	[InlineData("TITLE", "title", "Title", "title")]
	[InlineData("Title", "title", "Title", "title")]
	[InlineData("iPhone", "i_phone", "IPhone", "iPhone")]
	[InlineData("isHTML", "is_html", "IsHtml", "isHtml")]
	[InlineData("ABCDef", "abc_def", "AbcDef", "abcDef")]
	[InlineData("version2Beta", "version_2_beta", "Version2Beta", "version2Beta")]
	[InlineData("a", "a", "A", "a")]
	[InlineData("A", "a", "A", "a")]
	public void Words_SplitAtCaseAcronymAndDigitBoundaries(
		string text,
		string snake,
		string pascal,
		string camel
	)
	{
		text.ToSnakeCase().ShouldBe(snake);
		text.ToPascalCase().ShouldBe(pascal);
		text.ToCamelCase().ShouldBe(camel);
	}

	[Theory]
	[InlineData("hello world")]
	[InlineData("hello\tworld")]
	[InlineData("hello\r\nworld")]
	[InlineData("hello\nworld")]
	[InlineData("hello world")]
	[InlineData("hello.world")]
	[InlineData("hello-world")]
	[InlineData("hello_world")]
	[InlineData("hello,world!")]
	[InlineData("hello/world")]
	[InlineData("hello\\world")]
	[InlineData("  hello   world  ")]
	[InlineData("--hello__world--")]
	[InlineData("hello\U0001F642world")]
	public void Separators_SplitWords(string text)
	{
		text.ToSnakeCase().ShouldBe("hello_world");
		text.ToPascalCase().ShouldBe("HelloWorld");
		text.ToCamelCase().ShouldBe("helloWorld");
	}

	[Theory]
	[InlineData("")]
	[InlineData(" ")]
	[InlineData("   ")]
	[InlineData("\t\r\n")]
	[InlineData("-")]
	[InlineData("_-_")]
	[InlineData("...")]
	[InlineData("\U0001F642")]
	[InlineData("́")]
	public void TextWithoutLettersOrDigits_GivesEmptyString(string text)
	{
		text.ToSnakeCase().ShouldBeEmpty();
		text.ToPascalCase().ShouldBeEmpty();
		text.ToCamelCase().ShouldBeEmpty();
	}

	[Fact]
	public void CombiningMarks_StayWithTheirLetter()
	{
		"caféAu".ToSnakeCase().ShouldBe("café_au");
		"caféAu".ToPascalCase().ShouldBe("CaféAu");
		"école".ToPascalCase().ShouldBe("École");
	}

	[Fact]
	public void NonAsciiLetters_SplitAtCaseBoundaries()
	{
		"ÉcoleNormale".ToSnakeCase().ShouldBe("école_normale");
		"ÉcoleNormale".ToCamelCase().ShouldBe("écoleNormale");
	}

	[Fact]
	public void Pascal_UsesTitleCaseForDigraphs() =>
		"ǆemal new".ToPascalCase().ShouldBe("ǅemalNew");

	[Fact]
	public void Converters_AreCultureInvariant() => CultureScope.Run("tr-TR", () =>
		{
			"INDEX".ToSnakeCase().ShouldBe("index");
			"INDEX".ToPascalCase().ShouldBe("Index");
			"ISTANBULCity".ToCamelCase().ShouldBe("istanbulCity");
			"iPhone".ToSnakeCase().ShouldBe("i_phone");
		});
}
