using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>English title case.</summary>
public sealed class EnglishTitleCaseTests
{
	[Theory]
	[InlineData("the lord of the rings", "The Lord of the Rings")]
	[InlineData("a tale of two cities", "A Tale of Two Cities")]
	[InlineData("war and peace", "War and Peace")]
	[InlineData("of mice and men", "Of Mice and Men")]
	[InlineData("what are you up to", "What Are You Up To")]
	[InlineData("the end of the road", "The End of the Road")]
	[InlineData("to be or not to be", "To Be or Not to Be")]
	[InlineData("a walk in the park", "A Walk in the Park")]
	[InlineData("the cat in the hat", "The Cat in the Hat")]
	[InlineData("catch me if you can", "Catch Me If You Can")]
	[InlineData("THE LORD OF THE RINGS", "THE LORD OF THE RINGS")]
	[InlineData("Gone With The Wind", "Gone with the Wind")]
	[InlineData("a", "A")]
	[InlineData("a man from the north", "A Man from the North")]
	[InlineData("into the wild", "Into the Wild")]
	[InlineData("more than words", "More than Words")]
	[InlineData("upon the hill", "Upon the Hill")]
	[InlineData("what is it up to", "What Is It Up To")]
	[InlineData("", "")]
	public void TitleCase_MinorWords(string text, string expected) =>
		Languages.English.TitleCase(text).ShouldBe(expected);

	[Theory]
	[InlineData("up-to-date", "Up-to-Date")]
	[InlineData("a guide to up-to-date methods", "A Guide to Up-to-Date Methods")]
	[InlineData("well-known facts", "Well-Known Facts")]
	[InlineData("mother-in-law", "Mother-in-Law")]
	[InlineData("state-of-the-art tools", "State-of-the-Art Tools")]
	public void TitleCase_HyphenatedWords(string text, string expected) =>
		Languages.English.TitleCase(text).ShouldBe(expected);

	[Theory]
	[InlineData("NASA launches the iPhone", "NASA Launches the iPhone")]
	[InlineData("the fbi and NASA", "The Fbi and NASA")]
	[InlineData("a visit to McDonald farm", "A Visit to McDonald Farm")]
	[InlineData("meeting o'Brien", "Meeting o'Brien")]
	[InlineData("the U.S. and the U.K.", "The U.S. and the U.K.")]
	[InlineData("a day in the life of an eBay seller", "A Day in the Life of an eBay Seller")]
	public void TitleCase_KeepsAcronymsAndInnerCapitals(string text, string expected) =>
		Languages.English.TitleCase(text).ShouldBe(expected);

	[Theory]
	[InlineData("star wars: a new hope", "Star Wars: A New Hope")]
	[InlineData("wait! the end", "Wait! The End")]
	[InlineData("hello. the end", "Hello. the End")]
	[InlineData("\"the end\" of it", "\"The End\" of It")]
	[InlineData("what? the way", "What? The Way")]
	[InlineData("(the) end", "(The) End")]
	[InlineData("don't stop believing", "Don't Stop Believing")]
	public void TitleCase_PunctuationAndClauses(string text, string expected) =>
		Languages.English.TitleCase(text).ShouldBe(expected);

	[Theory]
	[InlineData("  the   lord  of the rings ", "  The   Lord  of the Rings ")]
	[InlineData("the\nend", "The\nEnd")]
	[InlineData("éclair of the day", "Éclair of the Day")]
	[InlineData("ÉCLAIR au chocolat", "ÉCLAIR Au Chocolat")]
	[InlineData("🐺 and the wolf", "🐺 and the Wolf")]
	public void TitleCase_KeepsSpacingAndGraphemes(string text, string expected) =>
		Languages.English.TitleCase(text).ShouldBe(expected);

	[Fact]
	public void TitleCase_IgnoresTheCurrentCulture() =>
		CultureScope
			.Run("tr-TR", () => Languages.English.TitleCase("a tale of idle fish"))
			.ShouldBe("A Tale of Idle Fish");
}
