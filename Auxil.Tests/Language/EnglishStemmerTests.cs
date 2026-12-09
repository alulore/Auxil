using Auxil.Language.Segments;

namespace Auxil.Tests.Language;

/// <summary>
/// The Snowball English stemmer against stems worked out by hand from the published algorithm, and against the
/// sample vocabulary on the algorithm's page for its 3.1.0 revision.
/// </summary>
public sealed class EnglishStemmerTests
{
	[Theory]
	[InlineData("running", "run")]
	[InlineData("ran", "ran")]
	[InlineData("generously", "generous")]
	[InlineData("happiness", "happi")]
	[InlineData("boats", "boat")]
	[InlineData("bring", "bring")]
	[InlineData("lass", "lass")]
	[InlineData("goes", "goe")]
	[InlineData("caresses", "caress")]
	[InlineData("ponies", "poni")]
	[InlineData("ties", "tie")]
	[InlineData("cries", "cri")]
	[InlineData("cats", "cat")]
	[InlineData("gas", "gas")]
	[InlineData("this", "this")]
	[InlineData("kiwis", "kiwi")]
	[InlineData("hopping", "hop")]
	[InlineData("hoping", "hope")]
	[InlineData("adding", "add")]
	[InlineData("agreed", "agre")]
	[InlineData("feed", "feed")]
	[InlineData("relational", "relat")]
	[InlineData("happily", "happili")]
	[InlineData("fairly", "fair")]
	[InlineData("agencies", "agenc")]
	[InlineData("communication", "communic")]
	[InlineData("community", "communiti")]
	[InlineData("organization", "organiz")]
	[InlineData("quickly", "quick")]
	[InlineData("by", "by")]
	[InlineData("say", "say")]
	[InlineData("cry", "cri")]
	[InlineData("is", "is")]
	public void Stem_FollowsTheAlgorithm(string word, string stem) =>
		EnglishStemmer.Stem(word).ShouldBe(stem);

	[Theory]
	[InlineData("dying", "die")]
	[InlineData("lying", "lie")]
	[InlineData("tying", "tie")]
	[InlineData("herring", "herring")]
	[InlineData("inning", "inning")]
	[InlineData("evening", "evening")]
	[InlineData("proceed", "proceed")]
	[InlineData("exceed", "exceed")]
	[InlineData("succeed", "succeed")]
	[InlineData("pasted", "paste")]
	[InlineData("paste", "paste")]
	[InlineData("universal", "universal")]
	[InlineData("university", "universiti")]
	[InlineData("geologist", "geolog")]
	[InlineData("geology", "geolog")]
	[InlineData("skis", "ski")]
	[InlineData("skies", "sky")]
	[InlineData("sky", "sky")]
	[InlineData("news", "news")]
	[InlineData("only", "onli")]
	[InlineData("early", "earli")]
	[InlineData("generate", "generat")]
	[InlineData("general", "general")]
	[InlineData("arsenic", "arsenic")]
	public void Stem_HandlesTheExceptionalForms(string word, string stem) =>
		EnglishStemmer.Stem(word).ShouldBe(stem);

	[Theory]
	[InlineData("consign", "consign")]
	[InlineData("consigned", "consign")]
	[InlineData("consigning", "consign")]
	[InlineData("consignment", "consign")]
	[InlineData("consist", "consist")]
	[InlineData("consistency", "consist")]
	[InlineData("consistently", "consist")]
	[InlineData("consisteth", "consisteth")]
	[InlineData("consistory", "consistori")]
	[InlineData("consolation", "consol")]
	[InlineData("consolatory", "consolatori")]
	[InlineData("consolidated", "consolid")]
	[InlineData("consolingly", "consol")]
	[InlineData("consonancy", "conson")]
	[InlineData("consortest", "consortest")]
	[InlineData("conspectuities", "conspectu")]
	[InlineData("conspicuously", "conspicu")]
	[InlineData("conspiracy", "conspiraci")]
	[InlineData("conspirant", "conspir")]
	[InlineData("knackeries", "knackeri")]
	[InlineData("knaveries", "knaveri")]
	[InlineData("knavish", "knavish")]
	[InlineData("kneeled", "kneel")]
	[InlineData("knees", "knee")]
	[InlineData("knelt", "knelt")]
	[InlineData("knewest", "knewest")]
	[InlineData("knicknacks", "knicknack")]
	[InlineData("knighthoods", "knighthood")]
	[InlineData("knightly", "knight")]
	[InlineData("knightsbridge", "knightsbridg")]
	[InlineData("knitted", "knit")]
	public void Stem_MatchesThePublishedSampleVocabulary(string word, string stem) =>
		EnglishStemmer.Stem(word).ShouldBe(stem);

	[Fact]
	public void Stem_ReadsAnotherApostropheAsTheSameOne() =>
		EnglishStemmer.Stem("weather’s").ShouldBe("weather");

	[Theory]
	[InlineData("weather's", "weather")]
	[InlineData("dogs'", "dog")]
	[InlineData("s'", "s'")]
	[InlineData("'s'", "s")]
	[InlineData("''s", "")]
	public void Stem_RemovesPossessives(string word, string stem) =>
		EnglishStemmer.Stem(word).ShouldBe(stem);
}
