using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>"a" or "an" decided by sound.</summary>
public sealed class EnglishArticleTests
{
	[Fact]
	public void WithArticle()
	{
		Cases.Each(
			(string phrase, string expected) =>
				Languages.English.WithArticle(phrase).ShouldBe(expected),
			[
				("hour", "an hour"),
				("unicorn", "a unicorn"),
				("FBI agent", "an FBI agent"),
				("URL", "a URL"),
				("8-year-old", "an 8-year-old"),
				("11", "an 11"),
				("1", "a 1"),
				("honest man", "an honest man"),
				("one-eyed cat", "a one-eyed cat"),
				("European", "a European"),
				("MRI", "an MRI"),
				("UFO", "a UFO"),
				("X-ray", "an X-ray"),
				("x-ray", "an x-ray"),
				("user", "a user"),
				("umbrella", "an umbrella"),
				("hotel", "a hotel"),
				("heir", "an heir"),
				("élan", "an élan"),
				("Élan", "an Élan"),
				("apple", "an apple"),
				("wolf", "a wolf"),
				("once-in-a-lifetime chance", "a once-in-a-lifetime chance"),
				("university", "a university"),
				("unimportant detail", "an unimportant detail"),
				("uninvited guest", "an uninvited guest"),
				("honour", "an honour"),
				("hourglass", "an hourglass"),
				("horse", "a horse"),
				("onerous task", "an onerous task"),
				("ewe", "a ewe"),
				("utensil", "a utensil"),
				("ugly troll", "an ugly troll"),
				("iPhone", "an iPhone"),
				("F.B.I. agent", "an F.B.I. agent"),
				("U.S. citizen", "a U.S. citizen"),
				("NASA mission", "a NASA mission"),
				("NATO ally", "a NATO ally"),
				("HTML page", "an HTML page"),
				("MP3 player", "an MP3 player"),
				("M4 rifle", "an M4 rifle"),
				("R2 unit", "an R2 unit"),
				("uranium ore", "a uranium ore"),
				("ewer", "a ewer"),
				("SQL query", "an SQL query"),
				("B movie", "a B movie"),
				("F-16", "an F-16"),
				("18th century", "an 18th century"),
				("80 percent", "an 80 percent"),
				("800", "an 800"),
				("8,000", "an 8,000"),
				("11,000", "an 11,000"),
				("1,000", "a 1,000"),
				("110", "a 110"),
				("180", "a 180"),
				("$8", "an $8"),
				("\"honest\" answer", "an \"honest\" answer"),
				("...", "a ..."),
				("  owl  ", "an owl"),
				("狼", "a 狼"),
			]
		);

		Cases.Each(
			(string phrase) =>
				Should.Throw<ArgumentException>(() => Languages.English.WithArticle(phrase)),
			["", "   "]
		);
	}

	[Fact]
	public void IndefiniteArticle()
	{
		Cases.Each(
			(string phrase, string expected) =>
				Languages.English.IndefiniteArticle(phrase).ShouldBe(expected),
			[("hour", "an"), ("dog", "a"), ("8", "an"), ("ÉCLAIR", "an")]
		);

		Should.Throw<ArgumentException>(() => Languages.English.IndefiniteArticle(string.Empty));
	}
}
