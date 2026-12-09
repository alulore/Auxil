namespace Auxil.Language;

/// <summary>Greek: plural rules, lists, number spelling and capitalization from CLDR. Get it from <see cref="Languages" />.</summary>
[PublicAPI]
public sealed partial class Greek : LanguageBase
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

	/// <summary>
	/// Writes the masculine ordinal as the number and "ος": "1ος", "21ος", "1.000ος". CLDR has no Greek
	/// ordinal suffix data, so this rule is written by hand.
	/// </summary>
	/// <param name="number">The number.</param>
	public override string OrdinalNumber(long number) => GroupedDigits(number) + "ος";
}
