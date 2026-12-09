using System.Text;
using Auxil.Common.Text;
using Auxil.Extensions;
using JetBrains.Annotations;

namespace Auxil.Tests.Extensions;

[TestSubject(typeof(StringBuilderExtensions))]
public sealed class StringBuilderExtensionsTest
{
	[Fact]
	public void PeekBack_ReturnsLastCharByDefault()
	{
		StringBuilder sb = new("hello");

		sb.PeekBack().ShouldBe("o");
	}

	[Fact]
	public void PeekBack_ReturnsLastCountChars()
	{
		StringBuilder sb = new("hello");

		sb.PeekBack(2).ShouldBe("lo");
		sb.PeekBack(5).ShouldBe("hello");
	}

	[Fact]
	public void PeekBack_ReturnsEmptyWhenCountOutOfRange()
	{
		StringBuilder sb = new("hello");

		sb.PeekBack(6).ShouldBe(string.Empty);
		sb.PeekBack(0).ShouldBe(string.Empty);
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

	[Theory]
	[InlineData(1, true, "hello")]
	[InlineData(2, true, "hell")]
	[InlineData(3, false, "hell")]
	[InlineData(1, false, "hello\r")]
	[InlineData(6, true, "")]
	[InlineData(0, true, "hello\r\n")]
	[InlineData(8, true, "")]
	[InlineData(8, false, "")]
	public void RemoveLast(int count, bool treatEndCharacterAsOne, string expected)
	{
		StringBuilder sb = new("hello\r\n");

		sb.RemoveLast(count, treatEndCharacterAsOne).ToString().ShouldBe(expected);
	}

	[Theory]
	[InlineData("a\r\nbc", 2, "a\r\n")]
	[InlineData("a\r\nbc", 3, "a")]
	[InlineData("a\r\nbc", 4, "")]
	[InlineData("a\r\nbc", 5, "")]
	[InlineData("\r\n\r\nbc", 2, "\r\n\r\n")]
	[InlineData("\r\n\r\nbc", 3, "\r\n")]
	[InlineData("x\r\n\r\n", 1, "x\r\n")]
	[InlineData("x\r\n\r\n", 2, "x")]
	[InlineData("a\nbc", 2, "a\n")]
	[InlineData("a\rbc", 2, "a\r")]
	[InlineData("", 1, "")]
	[InlineData("ab\U0001F642", 1, "ab")]
	[InlineData("abe\u0301", 1, "ab")]
	[InlineData("a\U0001F468\u200D\U0001F469", 2, "")]
	public void RemoveLast_CountsLineBreaksOnlyInTheRemovedPart(
		string text,
		int count,
		string expected
	)
	{
		StringBuilder sb = new(text);

		sb.RemoveLast(count).ToString().ShouldBe(expected);
	}

	[Theory]
	[InlineData("a\r\nbc", 2, true)]
	[InlineData("a\r\nbc", 2, false)]
	[InlineData("a\r\nb\r\n", 1, true)]
	[InlineData("a\r\nb\r\n", 3, true)]
	[InlineData("a\r\nb\r\n", 3, false)]
	[InlineData("\r\n\r\n\r\n", 2, true)]
	[InlineData("abc", 9, true)]
	public void RemoveLast_MatchesRemoveRight(string text, int count, bool treatEndCharacterAsOne)
	{
		StringBuilder sb = new(text);

		sb.RemoveLast(count, treatEndCharacterAsOne)
			.ToString()
			.ShouldBe(text.RemoveRight(count, treatEndCharacterAsOne));
	}

	private static StringBuilder RemoveLastRepeatedly(StringBuilder sb, int times)
	{
		for (int i = 0; i < times; i++)
		{
			sb.RemoveLast();
		}

		return sb;
	}

	[Fact]
	public void RemoveLast_OnAMillionCharacters_RemovesOneAtATime()
	{
		StringBuilder sb = new(new string('a', 1_000_000));

		RemoveLastRepeatedly(sb, 1_000).Length.ShouldBe(999_000);
	}

	[Fact]
	public void RemoveLast_RemovesAWholeClusterThatStartsBeforeTheWindow()
	{
		string cluster = "\U0001F468" + string.Concat(Enumerable.Repeat("‍\U0001F469", 10));
		StringBuilder sb = new("xxxxx" + cluster);

		sb.RemoveLast().ToString().ShouldBe("xxxxx");
	}
}
