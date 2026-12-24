using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Plural nouns: irregulars, rules, exceptions, compounds and capitalization.</summary>
public sealed class EnglishPluralTests
{
	[Fact]
	public void Plural()
	{
		Cases.Each(
			(string noun, string expected) => Languages.English.Plural(noun).ShouldBe(expected),
			[
				("child", "children"),
				("man", "men"),
				("woman", "women"),
				("person", "people"),
				("mouse", "mice"),
				("louse", "lice"),
				("goose", "geese"),
				("tooth", "teeth"),
				("foot", "feet"),
				("ox", "oxen"),
				("die", "dice"),
				("cactus", "cacti"),
				("crisis", "crises"),
				("phenomenon", "phenomena"),
				("criterion", "criteria"),
				("analysis", "analyses"),
				("bacterium", "bacteria"),
				("matrix", "matrices"),
				("quiz", "quizzes"),
				("fungus", "fungi"),
				("wolf", "wolves"),
				("knife", "knives"),
				("life", "lives"),
				("leaf", "leaves"),
				("half", "halves"),
				("shelf", "shelves"),
				("thief", "thieves"),
				("loaf", "loaves"),
				("wife", "wives"),
				("elf", "elves"),
				("calf", "calves"),
				("midwife", "midwives"),
				("bookshelf", "bookshelves"),
				("werewolf", "werewolves"),
				("roof", "roofs"),
				("chief", "chiefs"),
				("belief", "beliefs"),
				("chef", "chefs"),
				("cliff", "cliffs"),
				("proof", "proofs"),
				("behalf", "behalfs"),
				("potato", "potatoes"),
				("tomato", "tomatoes"),
				("hero", "heroes"),
				("echo", "echoes"),
				("veto", "vetoes"),
				("photo", "photos"),
				("piano", "pianos"),
				("radio", "radios"),
				("zoo", "zoos"),
				("video", "videos"),
				("city", "cities"),
				("story", "stories"),
				("soliloquy", "soliloquies"),
				("key", "keys"),
				("boy", "boys"),
				("day", "days"),
				("toy", "toys"),
				("bus", "buses"),
				("kiss", "kisses"),
				("dish", "dishes"),
				("church", "churches"),
				("box", "boxes"),
				("buzz", "buzzes"),
				("waltz", "waltzes"),
				("stomach", "stomachs"),
				("monarch", "monarchs"),
				("dog", "dogs"),
				("café", "cafés"),
				("virus", "viruses"),
				("mother-in-law", "mothers-in-law"),
				("passer-by", "passers-by"),
				("runner-up", "runners-up"),
				("commander-in-chief", "commanders-in-chief"),
				("cup of tea", "cups of tea"),
				("attorney general", "attorneys general"),
				("fishing boat", "fishing boats"),
				("grey wolf", "grey wolves"),
				("ex-wife", "ex-wives"),
				("X-ray", "X-rays"),
				("brother-in-arms", "brothers-in-arms"),
				("lady-in-waiting", "ladies-in-waiting"),
				("policewoman", "policewomen"),
				("fireman", "firemen"),
				("salesperson", "salespeople"),
				("grandchild", "grandchildren"),
				("dormouse", "dormice"),
				("man-of-war", "men-of-war"),
				("FBI agent", "FBI agents"),
				("human", "humans"),
				("German", "Germans"),
				("shaman", "shamans"),
				("ottoman", "ottomans"),
				("Wolf", "Wolves"),
				("WOLF", "WOLFs"),
				("Child", "Children"),
				("MONSTER", "MONSTERS"),
				("Man", "Men"),
				("Mouse", "Mice"),
				("Person", "People"),
				("City", "Cities"),
				("CITY", "CITYs"),
				("BOX", "BOXes"),
				("UFO", "UFOs"),
				("SWORD", "SWORDs"),
				("CD", "CDs"),
				("NPC", "NPCs"),
				("BOSS", "BOSSes"),
				("MIX", "MIXes"),
				("LUNCH", "LUNCHes"),
				("DISH", "DISHes"),
				("Potato", "Potatoes"),
				("Fish", "Fish"),
				("The Wolf", "The Wolves"),
				("Mother-In-Law", "Mothers-In-Law"),
				("  wolf  ", "wolves"),
				("wolf.", "wolves."),
				("(wolf)", "(wolves)"),
				("(fish)", "(fish)"),
				("\"elf\"", "\"elves\""),
				("(ox)", "(oxen)"),
				("(mother-in-law)", "(mothers-in-law)"),
				("(Child", "(Children"),
				("🐺", "🐺"),
				("...", "..."),
				("café", "cafés"),
				("wolf́", "wolf́s"),
				("🐺 wolf", "🐺 wolves"),
			]
		);

		Cases.Each(
			(string noun) => Languages.English.Plural(noun).ShouldBe(noun),
			[
				"fish",
				"sheep",
				"deer",
				"moose",
				"series",
				"species",
				"aircraft",
				"news",
				"salmon",
				"trout",
				"bighorn sheep",
				"Sheep",
			]
		);

		Cases.Each(
			(string noun) => Should.Throw<ArgumentException>(() => Languages.English.Plural(noun)),
			["", " ", "\t\n"]
		);

		CultureScope.Run("tr-TR", () => Languages.English.Plural("CITY")).ShouldBe("CITYs");
	}

	[Fact]
	public void PluralFor()
	{
		Cases.Each(
			(long count, string expected) =>
				Languages.English.PluralFor(count, "wolf").ShouldBe(expected),
			[(0, "wolves"), (1, "wolf"), (-1, "wolf"), (2, "wolves"), (1000, "wolves")]
		);

		Should.Throw<ArgumentException>(() => Languages.English.PluralFor(1, " "));
	}
}
