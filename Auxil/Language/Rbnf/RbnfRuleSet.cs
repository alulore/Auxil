namespace Auxil.Language.Rbnf;

/// <summary>A named group of rules.</summary>
/// <param name="Name">The name without the percent signs.</param>
/// <param name="IsPublic">True for <c>%name</c>, false for the private <c>%%name</c>.</param>
/// <param name="Negative">The rule for negative numbers (<c>-x</c>), if there is one.</param>
/// <param name="Rules">The rules, ordered by base value.</param>
internal sealed record RbnfRuleSet(
	string Name,
	bool IsPublic,
	RbnfRule? Negative,
	RbnfRule[] Rules
);
