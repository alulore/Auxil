using Auxil.Language;
using ILanguage = Auxil.Language.ILanguage;

namespace Auxil.Tests.Language;

/// <summary>List joining in every language and style, against the CLDR patterns.</summary>
public sealed class ListTests
{
	private static readonly string[] Letters = ["A", "B", "C", "D", "E"];

	[Theory]
	[InlineData("en", ListStyle.And, "A and B", "A, B, and C", "A, B, C, D, and E")]
	[InlineData("en", ListStyle.Or, "A or B", "A, B, or C", "A, B, C, D, or E")]
	[InlineData("en", ListStyle.Unit, "A, B", "A, B, C", "A, B, C, D, E")]
	[InlineData("fr", ListStyle.And, "A et B", "A, B et C", "A, B, C, D et E")]
	[InlineData("fr", ListStyle.Or, "A ou B", "A, B ou C", "A, B, C, D ou E")]
	[InlineData("fr", ListStyle.Unit, "A et B", "A, B et C", "A, B, C, D et E")]
	[InlineData("de", ListStyle.And, "A und B", "A, B und C", "A, B, C, D und E")]
	[InlineData("de", ListStyle.Or, "A oder B", "A, B oder C", "A, B, C, D oder E")]
	[InlineData("de", ListStyle.Unit, "A, B", "A, B und C", "A, B, C, D und E")]
	[InlineData("ru", ListStyle.And, "A и B", "A, B и C", "A, B, C, D и E")]
	[InlineData("ru", ListStyle.Or, "A или B", "A, B или C", "A, B, C, D или E")]
	[InlineData("ru", ListStyle.Unit, "A B", "A B C", "A B C D E")]
	[InlineData("el", ListStyle.And, "A και B", "A, B και C", "A, B, C, D και E")]
	[InlineData("el", ListStyle.Or, "A ή B", "A, B ή C", "A, B, C, D ή E")]
	[InlineData("el", ListStyle.Unit, "A, B", "A, B, C", "A, B, C, D, E")]
	[InlineData("ja", ListStyle.And, "A、B", "A、B、C", "A、B、C、D、E")]
	[InlineData("ja", ListStyle.Or, "AまたはB", "A、B、またはC", "A、B、C、D、またはE")]
	[InlineData("ja", ListStyle.Unit, "A B", "A B C", "A B C D E")]
	[InlineData("ko", ListStyle.And, "A 및 B", "A, B 및 C", "A, B, C, D 및 E")]
	[InlineData("ko", ListStyle.Or, "A 또는 B", "A, B 또는 C", "A, B, C, D 또는 E")]
	[InlineData("ko", ListStyle.Unit, "A B", "A B C", "A B C D E")]
	[InlineData("zh", ListStyle.And, "A和B", "A、B和C", "A、B、C、D和E")]
	[InlineData("zh", ListStyle.Or, "A或B", "A、B或C", "A、B、C、D或E")]
	[InlineData("zh", ListStyle.Unit, "AB", "ABC", "ABCDE")]
	public void JoinList_UsesTheLanguagePatterns(
		string code,
		ListStyle style,
		string two,
		string three,
		string five
	)
	{
		ILanguage language = Languages.Get(code);

		language.JoinList(Letters[..2], style).ShouldBe(two);
		language.JoinList(Letters[..3], style).ShouldBe(three);
		language.JoinList(Letters, style).ShouldBe(five);
	}

	[Theory]
	[InlineData("en", ListStyle.And)]
	[InlineData("fr", ListStyle.Or)]
	[InlineData("de", ListStyle.Unit)]
	[InlineData("ru", ListStyle.And)]
	[InlineData("el", ListStyle.Or)]
	[InlineData("ja", ListStyle.Unit)]
	[InlineData("ko", ListStyle.And)]
	[InlineData("zh", ListStyle.Or)]
	public void JoinList_EmptyListIsEmptyAndOneItemIsUnchanged(string code, ListStyle style)
	{
		ILanguage language = Languages.Get(code);

		language.JoinList([], style).ShouldBeEmpty();
		language.JoinList(["only"], style).ShouldBe("only");
	}

	[Fact]
	public void JoinList_DefaultStyleIsAnd() =>
		Languages.English.JoinList(Letters[..3]).ShouldBe("A, B, and C");

	[Fact]
	public void JoinList_UnknownStyleThrows() =>
		Should.Throw<ArgumentOutOfRangeException>(() =>
			Languages.English.JoinList(Letters, (ListStyle)99)
		);

	[Fact]
	public void JoinList_AcceptsAnyReadOnlyList()
	{
		List<string> list = ["x", "y", "z"];

		Languages.English.JoinList(list).ShouldBe("x, y, and z");
	}
}
