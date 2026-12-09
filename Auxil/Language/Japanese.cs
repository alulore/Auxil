namespace Auxil.Language;

/// <summary>Japanese: plural rules, lists, number spelling and capitalization from CLDR. Get it from <see cref="Languages" />.</summary>
[PublicAPI]
public sealed partial class Japanese : LanguageBase
{
	internal Japanese()
		: base(
			"ja",
			"Japanese",
			Generated.PluralRules.CardinalJa,
			Generated.PluralRules.OrdinalJa,
			Generated.ListPatternData.Ja,
			static () => Generated.RbnfJa.Data
		) { }

	internal override bool HasCase => false;

	internal override bool WordsAreCharacters => true;
}
