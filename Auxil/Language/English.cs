namespace Auxil.Language;

/// <summary>
/// English: plural rules, lists, number spelling and capitalization from CLDR, plus English grammar helpers:
/// articles, plurals, counts, possessives, title case, pronouns, verb agreement, relative time and rough counts.
/// Get it from <see cref="Languages" />. The English word lists come from <c>data/language/en</c>.
/// Every helper is culture-invariant and works on grapheme clusters, never the current culture.
/// </summary>
[PublicAPI]
public sealed partial class English : LanguageBase
{
	internal English()
		: base(
			"en",
			"English",
			Generated.PluralRules.CardinalEn,
			Generated.PluralRules.OrdinalEn,
			Generated.ListPatternData.En,
			static () => Generated.RbnfEn.Data
		) { }
}
