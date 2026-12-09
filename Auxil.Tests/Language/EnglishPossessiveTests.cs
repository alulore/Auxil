using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Possessive nouns and names.</summary>
public sealed class EnglishPossessiveTests
{
	[Theory]
	[InlineData("Maren", "Maren's")]
	[InlineData("James", "James's")]
	[InlineData("wolf", "wolf's")]
	[InlineData("the king of Spain", "the king of Spain's")]
	[InlineData("  Maren  ", "Maren's")]
	[InlineData("NASA", "NASA's")]
	[InlineData("the NPC", "the NPC's")]
	[InlineData("MONSTER", "MONSTER'S")]
	[InlineData("JAMES", "JAMES's")]
	[InlineData("Zoë", "Zoë's")]
	public void Possessive_DefaultStyle(string noun, string expected) =>
		Languages.English.Possessive(noun).ShouldBe(expected);

	[Theory]
	[InlineData("James", "James'")]
	[InlineData("Maren", "Maren's")]
	[InlineData("Jesus", "Jesus'")]
	[InlineData("JAMES", "JAMES'")]
	public void Possessive_ApostropheOnlyAfterS(string noun, string expected) =>
		Languages.English.Possessive(noun, PossessiveStyle.ApostropheOnlyAfterS).ShouldBe(expected);

	[Theory]
	[InlineData("Joneses", "Joneses'")]
	[InlineData("wolves", "wolves'")]
	[InlineData("the Joneses", "the Joneses'")]
	[InlineData("children", "children's")]
	[InlineData("people", "people's")]
	[InlineData("men", "men's")]
	public void Possessive_Plural(string noun, string expected) =>
		Languages.English.Possessive(noun, plural: true).ShouldBe(expected);

	[Fact]
	public void Possessive_PluralIgnoresStyle() =>
		Languages
			.English.Possessive("wolves", PossessiveStyle.AddApostropheS, plural: true)
			.ShouldBe("wolves'");

	[Theory]
	[InlineData("")]
	[InlineData("  ")]
	public void Possessive_RejectsEmptyNoun(string noun) =>
		Should.Throw<ArgumentException>(() => Languages.English.Possessive(noun));
}
