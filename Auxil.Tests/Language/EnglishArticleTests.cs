using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>"a" or "an" decided by sound.</summary>
public sealed class EnglishArticleTests
{
	[Theory]
	[InlineData("hour", "an hour")]
	[InlineData("unicorn", "a unicorn")]
	[InlineData("FBI agent", "an FBI agent")]
	[InlineData("URL", "a URL")]
	[InlineData("8-year-old", "an 8-year-old")]
	[InlineData("11", "an 11")]
	[InlineData("1", "a 1")]
	[InlineData("honest man", "an honest man")]
	[InlineData("one-eyed cat", "a one-eyed cat")]
	[InlineData("European", "a European")]
	[InlineData("MRI", "an MRI")]
	[InlineData("UFO", "a UFO")]
	[InlineData("X-ray", "an X-ray")]
	[InlineData("x-ray", "an x-ray")]
	[InlineData("user", "a user")]
	[InlineData("umbrella", "an umbrella")]
	[InlineData("hotel", "a hotel")]
	[InlineData("heir", "an heir")]
	[InlineData("élan", "an élan")]
	[InlineData("Élan", "an Élan")]
	[InlineData("apple", "an apple")]
	[InlineData("wolf", "a wolf")]
	[InlineData("once-in-a-lifetime chance", "a once-in-a-lifetime chance")]
	[InlineData("university", "a university")]
	[InlineData("unimportant detail", "an unimportant detail")]
	[InlineData("uninvited guest", "an uninvited guest")]
	[InlineData("honour", "an honour")]
	[InlineData("hourglass", "an hourglass")]
	[InlineData("horse", "a horse")]
	[InlineData("onerous task", "an onerous task")]
	[InlineData("ewe", "a ewe")]
	[InlineData("utensil", "a utensil")]
	[InlineData("ugly troll", "an ugly troll")]
	[InlineData("iPhone", "an iPhone")]
	[InlineData("F.B.I. agent", "an F.B.I. agent")]
	[InlineData("U.S. citizen", "a U.S. citizen")]
	[InlineData("NASA mission", "a NASA mission")]
	[InlineData("NATO ally", "a NATO ally")]
	[InlineData("HTML page", "an HTML page")]
	[InlineData("MP3 player", "an MP3 player")]
	[InlineData("M4 rifle", "an M4 rifle")]
	[InlineData("R2 unit", "an R2 unit")]
	[InlineData("uranium ore", "a uranium ore")]
	[InlineData("ewer", "a ewer")]
	[InlineData("SQL query", "an SQL query")]
	[InlineData("B movie", "a B movie")]
	[InlineData("F-16", "an F-16")]
	[InlineData("18th century", "an 18th century")]
	[InlineData("80 percent", "an 80 percent")]
	[InlineData("800", "an 800")]
	[InlineData("8,000", "an 8,000")]
	[InlineData("11,000", "an 11,000")]
	[InlineData("1,000", "a 1,000")]
	[InlineData("110", "a 110")]
	[InlineData("180", "a 180")]
	[InlineData("$8", "an $8")]
	[InlineData("\"honest\" answer", "an \"honest\" answer")]
	[InlineData("...", "a ...")]
	[InlineData("  owl  ", "an owl")]
	[InlineData("狼", "a 狼")]
	public void WithArticle_DecidesBySound(string phrase, string expected) =>
		Languages.English.WithArticle(phrase).ShouldBe(expected);

	[Theory]
	[InlineData("hour", "an")]
	[InlineData("dog", "a")]
	[InlineData("8", "an")]
	[InlineData("ÉCLAIR", "an")]
	public void IndefiniteArticle_ReturnsOnlyTheArticle(string phrase, string expected) =>
		Languages.English.IndefiniteArticle(phrase).ShouldBe(expected);

	[Theory]
	[InlineData("")]
	[InlineData("   ")]
	public void WithArticle_RejectsEmptyPhrase(string phrase) =>
		Should.Throw<ArgumentException>(() => Languages.English.WithArticle(phrase));

	[Fact]
	public void IndefiniteArticle_RejectsEmptyText() =>
		Should.Throw<ArgumentException>(() => Languages.English.IndefiniteArticle(string.Empty));
}
