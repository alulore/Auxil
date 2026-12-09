using System.Diagnostics.CodeAnalysis;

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
