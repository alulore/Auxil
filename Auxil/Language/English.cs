using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using Auxil.Language.Segments;

namespace Auxil.Language;

/// <summary>
/// English: plural rules, lists, number spelling and capitalization from CLDR, plus English grammar helpers:
/// articles, plurals, counts, possessives, title case, pronouns, verb agreement, relative time and rough counts.
/// Get it from <see cref="Languages" />. The English word lists come from <c>data/language/en</c>.
/// Every helper is culture-invariant and works on grapheme clusters, never the current culture.
/// </summary>
[PublicAPI]
[SuppressMessage(
	"Performance",
	"CA1822:Mark members as static",
	Justification = "Instance API by design: language objects are used polymorphically via ILanguage and Languages.English."
)]
public sealed partial class English : LanguageBase
{
	private static readonly FrozenSet<string> StopWords =
		Generated.EnglishStopWords.Words.ToFrozenSet(StringComparer.Ordinal);

	private static readonly FrozenSet<string> OrdinaryAbbreviationWords = new[]
	{
		"abs",
		"ad",
		"col",
		"diff",
		"ed",
		"gb",
		"hz",
		"kb",
		"lib",
		"mar",
		"mb",
		"min",
		"op",
		"org",
		"pc",
		"rep",
		"rev",
	}.ToFrozenSet(StringComparer.Ordinal);

	internal English()
		: base(
			"en",
			"English",
			Generated.PluralRules.CardinalEn,
			Generated.PluralRules.OrdinalEn,
			Generated.ListPatternData.En,
			static () => Generated.RbnfEn.Data
		) { }

	internal override IReadOnlySet<string> OrdinaryWordAbbreviations => OrdinaryAbbreviationWords;

	internal override bool IsStopWord(string word) => StopWords.Contains(word);

	internal override string Stem(string word) => EnglishStemmer.Stem(word);
}
