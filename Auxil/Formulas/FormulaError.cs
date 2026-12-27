namespace Auxil.Formulas;

/// <summary>One problem found in a formula, with where it is.</summary>
/// <param name="Code">A stable short code such as <c>F002</c>.</param>
/// <param name="Message">A plain English description, with a suggestion where possible.</param>
/// <param name="Source">The name the text came from, if known.</param>
/// <param name="Position">The index in the text, counted from 0.</param>
[PublicAPI]
public sealed record FormulaError(string Code, string Message, string? Source, int Position)
{
	/// <summary>Formats the problem as <c>source:column: error F002: message</c>, the column counted from 1.</summary>
	public override string ToString() =>
		$"{Source ?? "formula"}:{Position + 1}: error {Code}: {Message}";
}
