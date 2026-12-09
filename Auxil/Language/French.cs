namespace Auxil.Language;

/// <summary>French: plural rules, lists, number spelling and capitalization from CLDR. Get it from <see cref="Languages" />.</summary>
[PublicAPI]
public sealed partial class French : LanguageBase
{
	internal French()
		: base(
			"fr",
			"French",
			Generated.PluralRules.CardinalFr,
			Generated.PluralRules.OrdinalFr,
			Generated.ListPatternData.Fr,
			static () => Generated.RbnfFr.Data
		) { }
}
