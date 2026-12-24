using System.Text;
using Auxil.Common.Text;
using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(StringBuilderExtensions))]
public sealed class StringBuilderExtensionsTest
{
	[Fact]
	public void PeekBack()
	{
		StringBuilder sb = new("hello");

		sb.PeekBack().ShouldBe("o");

		StringBuilder sb2 = new("hello");

		sb2.PeekBack(2).ShouldBe("lo");
		sb2.PeekBack(5).ShouldBe("hello");

		StringBuilder sb3 = new("hello");

		sb3.PeekBack(6).ShouldBe(string.Empty);
		sb3.PeekBack(0).ShouldBe(string.Empty);
	}

	[Fact]
	public void PeekBack_ReturnsEmptyForEmptyBuilder()
	{
		StringBuilder sb = new();

		sb.PeekBack().ShouldBe(string.Empty);
	}

	[Fact]
	public void NewLine_AppendsSelectedNewLineCharacter()
	{
		StringBuilder sb = new("hello");

		sb.NewLine(NewLineCharacter.CarriageReturnLineFeed).ToString().ShouldBe("hello\r\n");
	}

	[Fact]
	public void AppendWithNewLine_AppendsValueAndNewLine()
	{
		StringBuilder sb = new("hello");

		sb.AppendWithNewLine("world").ToString().ShouldBe("helloworld\n");
	}

	[Fact]
	public void Tab_AppendsTabs()
	{
		StringBuilder sb = new();

		sb.Tab(3).ToString().ShouldBe("\t\t\t");
	}

	[Fact]
	public void IsEmpty_ReflectsLength()
	{
		StringBuilder sb = new();

		sb.IsEmpty.ShouldBeTrue();
		sb.Append('x').IsEmpty.ShouldBeFalse();
	}

	[Fact]
	public void Duplicate_CopiesContent()
	{
		StringBuilder sb = new("hello");

		StringBuilder copy = sb.Duplicate();

		copy.ToString().ShouldBe("hello");
		copy.Append('!').ShouldNotBeSameAs(sb);
	}

	[Fact]
	public void Prepend_InsertsAtStart()
	{
		StringBuilder sb = new("world");

		sb.Prepend("hello ").ToString().ShouldBe("hello world");
	}

	[Fact]
	public void RemoveLast()
	{
		Cases.Each(
			(int count, bool treatEndCharacterAsOne, string expected) =>
			{
				StringBuilder sb = new("hello\r\n");

				sb.RemoveLast(count, treatEndCharacterAsOne).ToString().ShouldBe(expected);
			},
			[
				(1, true, "hello"),
				(2, true, "hell"),
				(3, false, "hell"),
				(1, false, "hello\r"),
				(6, true, ""),
				(0, true, "hello\r\n"),
				(8, true, ""),
				(8, false, ""),
			]
		);

		Cases.Each(
			(string text, int count, string expected) =>
			{
				StringBuilder sb = new(text);

				sb.RemoveLast(count).ToString().ShouldBe(expected);
			},
			[
				("a\r\nbc", 2, "a\r\n"),
				("a\r\nbc", 3, "a"),
				("a\r\nbc", 4, ""),
				("a\r\nbc", 5, ""),
				("\r\n\r\nbc", 2, "\r\n\r\n"),
				("\r\n\r\nbc", 3, "\r\n"),
				("x\r\n\r\n", 1, "x\r\n"),
				("x\r\n\r\n", 2, "x"),
				("a\nbc", 2, "a\n"),
				("a\rbc", 2, "a\r"),
				("", 1, ""),
				("ab\U0001F642", 1, "ab"),
				("abe\u0301", 1, "ab"),
				("a\U0001F468\u200D\U0001F469", 2, ""),
			]
		);

		Cases.Each(
			(string text, int count, bool treatEndCharacterAsOne) =>
			{
				StringBuilder sb = new(text);

				sb.RemoveLast(count, treatEndCharacterAsOne)
					.ToString()
					.ShouldBe(text.RemoveRight(count, treatEndCharacterAsOne));
			},
			[
				("a\r\nbc", 2, true),
				("a\r\nbc", 2, false),
				("a\r\nb\r\n", 1, true),
				("a\r\nb\r\n", 3, true),
				("a\r\nb\r\n", 3, false),
				("\r\n\r\n\r\n", 2, true),
				("abc", 9, true),
			]
		);

		StringBuilder sb2 = new(new string('a', 1_000_000));

		RemoveLastRepeatedly(sb2, 1_000).Length.ShouldBe(999_000);

		string cluster = "\U0001F468" + string.Concat(Enumerable.Repeat("‍\U0001F469", 10));
		StringBuilder sb3 = new("xxxxx" + cluster);

		sb3.RemoveLast().ToString().ShouldBe("xxxxx");
	}

	private static StringBuilder RemoveLastRepeatedly(StringBuilder sb, int times)
	{
		for (int i = 0; i < times; i++)
		{
			sb.RemoveLast();
		}

		return sb;
	}
}
