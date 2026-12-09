namespace Auxil.Language;

/// <summary>English: plural rules, lists, number spelling and capitalization from CLDR. Get it from <see cref="Languages" />.</summary>
[PublicAPI]
public sealed class English : LanguageBase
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
