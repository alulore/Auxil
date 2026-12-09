namespace Auxil.Language;

/// <summary>Greek: plural rules, lists, number spelling and capitalization from CLDR. Get it from <see cref="Languages" />.</summary>
[PublicAPI]
public sealed class Greek : LanguageBase
{
	internal Greek()
		: base(
			"el",
			"Greek",
			Generated.PluralRules.CardinalEl,
			Generated.PluralRules.OrdinalEl,
			Generated.ListPatternData.El,
			static () => Generated.RbnfEl.Data
		) { }
}
