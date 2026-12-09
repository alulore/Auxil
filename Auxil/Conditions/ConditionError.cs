namespace Auxil.Conditions;

/// <summary>One problem found in a condition, with where it is.</summary>
/// <param name="Severity">Whether the condition is unusable or only suspicious.</param>
/// <param name="Code">A stable short code such as <c>R004</c>.</param>
/// <param name="Message">A plain English description, with a suggestion where possible.</param>
/// <param name="Source">The name the text came from, if known.</param>
/// <param name="Position">The index in the text, counted from 0.</param>
[PublicAPI]
public sealed record ConditionError(
	ConditionSeverity Severity,
	string Code,
	string Message,
	string? Source,
	int Position
)
{
	/// <summary>Formats the problem as <c>source:column: error R004: message</c>, the column counted from 1.</summary>
	public override string ToString() =>
		$"{Source ?? "condition"}:{Position + 1}: {(Severity == ConditionSeverity.Error ? "error" : "warning")} {Code}: {Message}";
}
