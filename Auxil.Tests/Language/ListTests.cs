using Auxil.Language;
using ILanguage = Auxil.Language.ILanguage;

namespace Auxil.Tests.Language;

/// <summary>List joining in every language and style, against the CLDR patterns.</summary>
public sealed class ListTests
{
	private static readonly string[] Letters = ["A", "B", "C", "D", "E"];

	[Fact]
	public void JoinList()
	{
		Cases.Each(
			(string code, ListStyle style, string two, string three, string five) =>
			{
				ILanguage language = Languages.Get(code);

				language.JoinList(Letters[..2], style).ShouldBe(two);
				language.JoinList(Letters[..3], style).ShouldBe(three);
				language.JoinList(Letters, style).ShouldBe(five);
			},
			[
				("en", ListStyle.And, "A and B", "A, B, and C", "A, B, C, D, and E"),
				("en", ListStyle.Or, "A or B", "A, B, or C", "A, B, C, D, or E"),
				("en", ListStyle.Unit, "A, B", "A, B, C", "A, B, C, D, E"),
				("fr", ListStyle.And, "A et B", "A, B et C", "A, B, C, D et E"),
				("fr", ListStyle.Or, "A ou B", "A, B ou C", "A, B, C, D ou E"),
				("fr", ListStyle.Unit, "A et B", "A, B et C", "A, B, C, D et E"),
				("de", ListStyle.And, "A und B", "A, B und C", "A, B, C, D und E"),
				("de", ListStyle.Or, "A oder B", "A, B oder C", "A, B, C, D oder E"),
				("de", ListStyle.Unit, "A, B", "A, B und C", "A, B, C, D und E"),
				("ru", ListStyle.And, "A и B", "A, B и C", "A, B, C, D и E"),
				("ru", ListStyle.Or, "A или B", "A, B или C", "A, B, C, D или E"),
				("ru", ListStyle.Unit, "A B", "A B C", "A B C D E"),
				("el", ListStyle.And, "A και B", "A, B και C", "A, B, C, D και E"),
				("el", ListStyle.Or, "A ή B", "A, B ή C", "A, B, C, D ή E"),
				("el", ListStyle.Unit, "A, B", "A, B, C", "A, B, C, D, E"),
				("ja", ListStyle.And, "A、B", "A、B、C", "A、B、C、D、E"),
				("ja", ListStyle.Or, "AまたはB", "A、B、またはC", "A、B、C、D、またはE"),
				("ja", ListStyle.Unit, "A B", "A B C", "A B C D E"),
				("ko", ListStyle.And, "A 및 B", "A, B 및 C", "A, B, C, D 및 E"),
				("ko", ListStyle.Or, "A 또는 B", "A, B 또는 C", "A, B, C, D 또는 E"),
				("ko", ListStyle.Unit, "A B", "A B C", "A B C D E"),
				("zh", ListStyle.And, "A和B", "A、B和C", "A、B、C、D和E"),
				("zh", ListStyle.Or, "A或B", "A、B或C", "A、B、C、D或E"),
				("zh", ListStyle.Unit, "AB", "ABC", "ABCDE"),
			]
		);

		Cases.Each(
			(string code, ListStyle style) =>
			{
				ILanguage language = Languages.Get(code);

				language.JoinList([], style).ShouldBeEmpty();
				language.JoinList(["only"], style).ShouldBe("only");
			},
			[
				("en", ListStyle.And),
				("fr", ListStyle.Or),
				("de", ListStyle.Unit),
				("ru", ListStyle.And),
				("el", ListStyle.Or),
				("ja", ListStyle.Unit),
				("ko", ListStyle.And),
				("zh", ListStyle.Or),
			]
		);

		Languages.English.JoinList(Letters[..3]).ShouldBe("A, B, and C");
		Should.Throw<ArgumentOutOfRangeException>(() =>
			Languages.English.JoinList(Letters, (ListStyle)99)
		);

		List<string> list = ["x", "y", "z"];

		Languages.English.JoinList(list).ShouldBe("x, y, and z");
	}
}
