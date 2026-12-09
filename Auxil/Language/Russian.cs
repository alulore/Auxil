namespace Auxil.Language;

/// <summary>Russian: plural rules, lists, number spelling and capitalization from CLDR. Get it from <see cref="Languages" />.</summary>
[PublicAPI]
public sealed partial class Russian : LanguageBase
{
	internal Russian()
		: base(
			"ru",
			"Russian",
			Generated.PluralRules.CardinalRu,
			Generated.PluralRules.OrdinalRu,
			Generated.ListPatternData.Ru,
			static () => Generated.RbnfRu.Data
		) { }
}
