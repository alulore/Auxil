using Auxil.Language;

namespace Auxil.Tests.Language;

/// <summary>Plural nouns: irregulars, rules, exceptions, compounds and capitalization.</summary>
public sealed class EnglishPluralTests
{
	[Theory]
	[InlineData("child", "children")]
	[InlineData("man", "men")]
	[InlineData("woman", "women")]
	[InlineData("person", "people")]
	[InlineData("mouse", "mice")]
	[InlineData("louse", "lice")]
	[InlineData("goose", "geese")]
	[InlineData("tooth", "teeth")]
	[InlineData("foot", "feet")]
	[InlineData("ox", "oxen")]
	[InlineData("die", "dice")]
	[InlineData("cactus", "cacti")]
	[InlineData("crisis", "crises")]
	[InlineData("phenomenon", "phenomena")]
	[InlineData("criterion", "criteria")]
	[InlineData("analysis", "analyses")]
	[InlineData("bacterium", "bacteria")]
	[InlineData("matrix", "matrices")]
	[InlineData("quiz", "quizzes")]
	[InlineData("fungus", "fungi")]
	public void Plural_Irregular(string noun, string expected) =>
		Languages.English.Plural(noun).ShouldBe(expected);

	[Theory]
	[InlineData("fish")]
	[InlineData("sheep")]
	[InlineData("deer")]
	[InlineData("moose")]
	[InlineData("series")]
	[InlineData("species")]
	[InlineData("aircraft")]
	[InlineData("news")]
	[InlineData("salmon")]
	[InlineData("trout")]
	[InlineData("bighorn sheep")]
	[InlineData("Sheep")]
	public void Plural_Unchanged(string noun) => Languages.English.Plural(noun).ShouldBe(noun);

	[Theory]
	[InlineData("wolf", "wolves")]
	[InlineData("knife", "knives")]
	[InlineData("life", "lives")]
	[InlineData("leaf", "leaves")]
	[InlineData("half", "halves")]
	[InlineData("shelf", "shelves")]
	[InlineData("thief", "thieves")]
	[InlineData("loaf", "loaves")]
	[InlineData("wife", "wives")]
	[InlineData("elf", "elves")]
	[InlineData("calf", "calves")]
	[InlineData("midwife", "midwives")]
	[InlineData("bookshelf", "bookshelves")]
	[InlineData("werewolf", "werewolves")]
	public void Plural_FToVes(string noun, string expected) =>
		Languages.English.Plural(noun).ShouldBe(expected);

	[Theory]
	[InlineData("roof", "roofs")]
	[InlineData("chief", "chiefs")]
	[InlineData("belief", "beliefs")]
	[InlineData("chef", "chefs")]
	[InlineData("cliff", "cliffs")]
	[InlineData("proof", "proofs")]
	[InlineData("behalf", "behalfs")]
	public void Plural_FExceptionsAreRegular(string noun, string expected) =>
		Languages.English.Plural(noun).ShouldBe(expected);

	[Theory]
	[InlineData("potato", "potatoes")]
	[InlineData("tomato", "tomatoes")]
	[InlineData("hero", "heroes")]
	[InlineData("echo", "echoes")]
	[InlineData("veto", "vetoes")]
	[InlineData("photo", "photos")]
	[InlineData("piano", "pianos")]
	[InlineData("radio", "radios")]
	[InlineData("zoo", "zoos")]
	[InlineData("video", "videos")]
	public void Plural_EndingInO(string noun, string expected) =>
		Languages.English.Plural(noun).ShouldBe(expected);

	[Theory]
	[InlineData("city", "cities")]
	[InlineData("story", "stories")]
	[InlineData("soliloquy", "soliloquies")]
	[InlineData("key", "keys")]
	[InlineData("boy", "boys")]
	[InlineData("day", "days")]
	[InlineData("toy", "toys")]
	[InlineData("bus", "buses")]
	[InlineData("kiss", "kisses")]
	[InlineData("dish", "dishes")]
	[InlineData("church", "churches")]
	[InlineData("box", "boxes")]
	[InlineData("buzz", "buzzes")]
	[InlineData("waltz", "waltzes")]
	[InlineData("stomach", "stomachs")]
	[InlineData("monarch", "monarchs")]
	[InlineData("dog", "dogs")]
	[InlineData("café", "cafés")]
	[InlineData("virus", "viruses")]
	public void Plural_SuffixRules(string noun, string expected) =>
		Languages.English.Plural(noun).ShouldBe(expected);

	[Theory]
	[InlineData("mother-in-law", "mothers-in-law")]
	[InlineData("passer-by", "passers-by")]
	[InlineData("runner-up", "runners-up")]
	[InlineData("commander-in-chief", "commanders-in-chief")]
	[InlineData("cup of tea", "cups of tea")]
	[InlineData("attorney general", "attorneys general")]
	[InlineData("fishing boat", "fishing boats")]
	[InlineData("grey wolf", "grey wolves")]
	[InlineData("ex-wife", "ex-wives")]
	[InlineData("X-ray", "X-rays")]
	[InlineData("brother-in-arms", "brothers-in-arms")]
	[InlineData("lady-in-waiting", "ladies-in-waiting")]
	[InlineData("policewoman", "policewomen")]
	[InlineData("fireman", "firemen")]
	[InlineData("salesperson", "salespeople")]
	[InlineData("grandchild", "grandchildren")]
	[InlineData("dormouse", "dormice")]
	[InlineData("man-of-war", "men-of-war")]
	[InlineData("FBI agent", "FBI agents")]
	public void Plural_Compounds(string noun, string expected) =>
		Languages.English.Plural(noun).ShouldBe(expected);

	[Theory]
	[InlineData("human", "humans")]
	[InlineData("German", "Germans")]
	[InlineData("shaman", "shamans")]
	[InlineData("ottoman", "ottomans")]
	public void Plural_ManWordsThatAreNotCompounds(string noun, string expected) =>
		Languages.English.Plural(noun).ShouldBe(expected);

	[Theory]
	[InlineData("Wolf", "Wolves")]
	[InlineData("WOLF", "WOLFs")]
	[InlineData("Child", "Children")]
	[InlineData("MONSTER", "MONSTERS")]
	[InlineData("Man", "Men")]
	[InlineData("Mouse", "Mice")]
	[InlineData("Person", "People")]
	[InlineData("City", "Cities")]
	[InlineData("CITY", "CITYs")]
	[InlineData("BOX", "BOXes")]
	[InlineData("UFO", "UFOs")]
	[InlineData("SWORD", "SWORDs")]
	[InlineData("CD", "CDs")]
	[InlineData("NPC", "NPCs")]
	[InlineData("BOSS", "BOSSes")]
	[InlineData("MIX", "MIXes")]
	[InlineData("LUNCH", "LUNCHes")]
	[InlineData("DISH", "DISHes")]
	[InlineData("Potato", "Potatoes")]
	[InlineData("Fish", "Fish")]
	[InlineData("The Wolf", "The Wolves")]
	[InlineData("Mother-In-Law", "Mothers-In-Law")]
	public void Plural_KeepsCapitalization(string noun, string expected) =>
		Languages.English.Plural(noun).ShouldBe(expected);

	[Theory]
	[InlineData("  wolf  ", "wolves")]
	[InlineData("wolf.", "wolves.")]
	[InlineData("(wolf)", "(wolves)")]
	[InlineData("(fish)", "(fish)")]
	[InlineData("\"elf\"", "\"elves\"")]
	[InlineData("(ox)", "(oxen)")]
	[InlineData("(mother-in-law)", "(mothers-in-law)")]
	[InlineData("(Child", "(Children")]
	public void Plural_TrimsWhiteSpaceAndKeepsTrailingPunctuation(string noun, string expected) =>
		Languages.English.Plural(noun).ShouldBe(expected);

	[Theory]
	[InlineData("")]
	[InlineData(" ")]
	[InlineData("\t\n")]
	public void Plural_RejectsEmptyNoun(string noun) =>
		Should.Throw<ArgumentException>(() => Languages.English.Plural(noun));

	[Theory]
	[InlineData(0, "wolves")]
	[InlineData(1, "wolf")]
	[InlineData(-1, "wolf")]
	[InlineData(2, "wolves")]
	[InlineData(1000, "wolves")]
	public void PluralFor_UsesTheCountCategory(long count, string expected) =>
		Languages.English.PluralFor(count, "wolf").ShouldBe(expected);

	[Fact]
	public void PluralFor_RejectsEmptyNoun() =>
		Should.Throw<ArgumentException>(() => Languages.English.PluralFor(1, " "));

	[Theory]
	[InlineData("🐺", "🐺")]
	[InlineData("...", "...")]
	[InlineData("café", "cafés")]
	[InlineData("wolf́", "wolf́s")]
	[InlineData("🐺 wolf", "🐺 wolves")]
	public void Plural_KeepsGraphemesIntact(string noun, string expected) =>
		Languages.English.Plural(noun).ShouldBe(expected);

	[Fact]
	public void Plural_IgnoresTheCurrentCulture() =>
		CultureScope.Run("tr-TR", () => Languages.English.Plural("CITY")).ShouldBe("CITYs");
}
