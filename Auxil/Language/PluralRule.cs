namespace Auxil.Language;

/// <summary>A compiled CLDR plural rule.</summary>
/// <param name="operands">The operands of the number.</param>
internal delegate PluralCategory PluralRule(in PluralOperands operands);
