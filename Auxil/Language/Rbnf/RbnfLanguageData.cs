namespace Auxil.Language.Rbnf;

/// <summary>The generated rule-based number format data of one language.</summary>
/// <param name="GroupSeparator">The digit group separator of the language.</param>
/// <param name="RuleSets">The rule sets, ordered by name. Targets are indexes into this array.</param>
internal sealed record RbnfLanguageData(string GroupSeparator, RbnfRuleSet[] RuleSets);
