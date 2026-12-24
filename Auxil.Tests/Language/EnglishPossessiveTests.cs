using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Possessive nouns and names.</summary>
public sealed class EnglishPossessiveTests
{
	[Fact]
	public void Possessive()
	{
		Cases.Each(
			(string noun, string expected) => Languages.English.Possessive(noun).ShouldBe(expected),
			[
				("Maren", "Maren's"),
				("James", "James's"),
				("wolf", "wolf's"),
				("the king of Spain", "the king of Spain's"),
				("  Maren  ", "Maren's"),
				("NASA", "NASA's"),
				("the NPC", "the NPC's"),
				("MONSTER", "MONSTER'S"),
				("JAMES", "JAMES's"),
				("Zoë", "Zoë's"),
			]
		);

		Cases.Each(
			(string noun, string expected) =>
				Languages
					.English.Possessive(noun, PossessiveStyle.ApostropheOnlyAfterS)
					.ShouldBe(expected),
			[("James", "James'"), ("Maren", "Maren's"), ("Jesus", "Jesus'"), ("JAMES", "JAMES'")]
		);

		Cases.Each(
			(string noun, string expected) =>
				Languages.English.Possessive(noun, plural: true).ShouldBe(expected),
			[
				("Joneses", "Joneses'"),
				("wolves", "wolves'"),
				("the Joneses", "the Joneses'"),
				("children", "children's"),
				("people", "people's"),
				("men", "men's"),
			]
		);

		Languages
			.English.Possessive("wolves", PossessiveStyle.AddApostropheS, plural: true)
			.ShouldBe("wolves'");

		Cases.Each(
			(string noun) =>
				Should.Throw<ArgumentException>(() => Languages.English.Possessive(noun)),
			["", "  "]
		);
	}
}
