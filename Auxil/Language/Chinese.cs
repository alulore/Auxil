namespace Auxil.Language;

/// <summary>Chinese: plural rules, lists, number spelling and capitalization from CLDR. Get it from <see cref="Languages" />.</summary>
[PublicAPI]
public sealed partial class Chinese : LanguageBase
{
	internal Chinese()
		: base(
			"zh",
			"Chinese",
			Generated.PluralRules.CardinalZh,
			Generated.PluralRules.OrdinalZh,
			Generated.ListPatternData.Zh,
			static () => Generated.RbnfZh.Data
		) { }

	internal override bool HasCase => false;

	internal override bool WordsAreCharacters => true;
}
