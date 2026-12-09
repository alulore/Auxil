namespace Auxil.Language;

/// <summary>German: plural rules, lists, number spelling and capitalization from CLDR. Get it from <see cref="Languages" />.</summary>
[PublicAPI]
public sealed class German : LanguageBase
{
	internal German()
		: base(
			"de",
			"German",
			Generated.PluralRules.CardinalDe,
			Generated.PluralRules.OrdinalDe,
			Generated.ListPatternData.De,
			static () => Generated.RbnfDe.Data
		) { }
}
