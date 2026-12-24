using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(StringExtensions))]
public sealed class StringCasingTest
{
	[Fact]
	public void Words_SplitAtCaseAcronymAndDigitBoundaries() =>
		Cases.Each(
			(string text, string snake, string pascal, string camel) =>
			{
				text.ToSnakeCase().ShouldBe(snake);
				text.ToPascalCase().ShouldBe(pascal);
				text.ToCamelCase().ShouldBe(camel);
			},
			[
				("hello", "hello", "Hello", "hello"),
				("50times", "50_times", "50Times", "50Times"),
				("test this", "test_this", "TestThis", "testThis"),
				("HelloWorldABC", "hello_world_abc", "HelloWorldAbc", "helloWorldAbc"),
				("helloWorldABC", "hello_world_abc", "HelloWorldAbc", "helloWorldAbc"),
				(
					"Hello-WorldABC123",
					"hello_world_abc_123",
					"HelloWorldAbc123",
					"helloWorldAbc123"
				),
				(
					"hello-worldABC123",
					"hello_world_abc_123",
					"HelloWorldAbc123",
					"helloWorldAbc123"
				),
				("XMLHttpRequest", "xml_http_request", "XmlHttpRequest", "xmlHttpRequest"),
				("HelloWorld", "hello_world", "HelloWorld", "helloWorld"),
				("helloWorld", "hello_world", "HelloWorld", "helloWorld"),
				("TITLE", "title", "Title", "title"),
				("Title", "title", "Title", "title"),
				("iPhone", "i_phone", "IPhone", "iPhone"),
				("isHTML", "is_html", "IsHtml", "isHtml"),
				("ABCDef", "abc_def", "AbcDef", "abcDef"),
				("version2Beta", "version_2_beta", "Version2Beta", "version2Beta"),
				("a", "a", "A", "a"),
				("A", "a", "A", "a"),
			]
		);

	[Fact]
	public void Separators_SplitWords() =>
		Cases.Each(
			(string text) =>
			{
				text.ToSnakeCase().ShouldBe("hello_world");
				text.ToPascalCase().ShouldBe("HelloWorld");
				text.ToCamelCase().ShouldBe("helloWorld");
			},
			[
				"hello world",
				"hello\tworld",
				"hello\r\nworld",
				"hello\nworld",
				"hello world",
				"hello.world",
				"hello-world",
				"hello_world",
				"hello,world!",
				"hello/world",
				"hello\\world",
				"  hello   world  ",
				"--hello__world--",
				"hello\U0001F642world",
			]
		);

	[Fact]
	public void TextWithoutLettersOrDigits_GivesEmptyString() =>
		Cases.Each(
			(string text) =>
			{
				text.ToSnakeCase().ShouldBeEmpty();
				text.ToPascalCase().ShouldBeEmpty();
				text.ToCamelCase().ShouldBeEmpty();
			},
			["", " ", "   ", "\t\r\n", "-", "_-_", "...", "\U0001F642", "́"]
		);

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
