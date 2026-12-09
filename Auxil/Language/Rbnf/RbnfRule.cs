namespace Auxil.Language.Rbnf;

/// <summary>A compiled rule: the numbers it covers start at <see cref="BaseValue" />.</summary>
/// <param name="BaseValue">The smallest number the rule is for.</param>
/// <param name="Divisor">The divisor of the quotient and remainder substitutions.</param>
/// <param name="RollBack">
/// True when the rule has a remainder, and its base is not a multiple of the divisor. Such a rule
/// must not be used for a number that divides evenly: the rule before it is used instead.
/// </param>
/// <param name="Parts">The text and substitutions.</param>
internal sealed record RbnfRule(ulong BaseValue, ulong Divisor, bool RollBack, RbnfPart[] Parts);
