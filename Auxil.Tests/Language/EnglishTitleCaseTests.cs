using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>English title case.</summary>
public sealed class EnglishTitleCaseTests
{
	[Fact]
	public void TitleCase()
	{
		Cases.Each(
			(string text, string expected) => Languages.English.TitleCase(text).ShouldBe(expected),
			[
				("the lord of the rings", "The Lord of the Rings"),
				("a tale of two cities", "A Tale of Two Cities"),
				("war and peace", "War and Peace"),
				("of mice and men", "Of Mice and Men"),
				("what are you up to", "What Are You Up To"),
				("the end of the road", "The End of the Road"),
				("to be or not to be", "To Be or Not to Be"),
				("a walk in the park", "A Walk in the Park"),
				("the cat in the hat", "The Cat in the Hat"),
				("catch me if you can", "Catch Me If You Can"),
				("THE LORD OF THE RINGS", "THE LORD OF THE RINGS"),
				("Gone With The Wind", "Gone with the Wind"),
				("a", "A"),
				("a man from the north", "A Man from the North"),
				("into the wild", "Into the Wild"),
				("more than words", "More than Words"),
				("upon the hill", "Upon the Hill"),
				("what is it up to", "What Is It Up To"),
				("", ""),
				("up-to-date", "Up-to-Date"),
				("a guide to up-to-date methods", "A Guide to Up-to-Date Methods"),
				("well-known facts", "Well-Known Facts"),
				("mother-in-law", "Mother-in-Law"),
				("state-of-the-art tools", "State-of-the-Art Tools"),
				("NASA launches the iPhone", "NASA Launches the iPhone"),
				("the fbi and NASA", "The Fbi and NASA"),
				("a visit to McDonald farm", "A Visit to McDonald Farm"),
				("meeting o'Brien", "Meeting o'Brien"),
				("the U.S. and the U.K.", "The U.S. and the U.K."),
				("a day in the life of an eBay seller", "A Day in the Life of an eBay Seller"),
				("star wars: a new hope", "Star Wars: A New Hope"),
				("wait! the end", "Wait! The End"),
				("hello. the end", "Hello. the End"),
				("\"the end\" of it", "\"The End\" of It"),
				("what? the way", "What? The Way"),
				("(the) end", "(The) End"),
				("don't stop believing", "Don't Stop Believing"),
				("  the   lord  of the rings ", "  The   Lord  of the Rings "),
				("the\nend", "The\nEnd"),
				("éclair of the day", "Éclair of the Day"),
				("ÉCLAIR au chocolat", "ÉCLAIR Au Chocolat"),
				("🐺 and the wolf", "🐺 and the Wolf"),
			]
		);

		CultureScope
			.Run("tr-TR", () => Languages.English.TitleCase("a tale of idle fish"))
			.ShouldBe("A Tale of Idle Fish");
	}
}
