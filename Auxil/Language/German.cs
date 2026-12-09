namespace Auxil.Language;

/// <summary>German: plural rules, lists, number spelling and capitalization from CLDR. Get it from <see cref="Languages" />.</summary>
[PublicAPI]
public sealed partial class German : LanguageBase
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

	/// <summary>
	/// Writes an ordinal as the number and a full stop: "21.", "1.000.". CLDR has no German
	/// <c>digits-ordinal</c>, so this rule is written by hand.
	/// </summary>
	/// <param name="number">The number.</param>
	public override string OrdinalNumber(long number) => GroupedDigits(number) + ".";
}
