namespace Auxil.Language;

/// <summary>Korean: plural rules, lists, number spelling and capitalization from CLDR. Get it from <see cref="Languages" />.</summary>
[PublicAPI]
public sealed partial class Korean : LanguageBase
{
	internal Korean()
		: base(
			"ko",
			"Korean",
			Generated.PluralRules.CardinalKo,
			Generated.PluralRules.OrdinalKo,
			Generated.ListPatternData.Ko,
			static () => Generated.RbnfKo.Data
		) { }

	internal override bool HasCase => false;
}
