namespace Auxil.Templates;

/// <summary>One problem found in a template, with where it is.</summary>
/// <param name="Severity">Whether the template is unusable or only suspicious.</param>
/// <param name="Code">A stable short code such as <c>T005</c>.</param>
/// <param name="Message">A plain English description, with a suggestion where possible.</param>
/// <param name="Source">The template name or file the text came from, if known.</param>
/// <param name="Line">The line, counted from 1. Zero when the problem has no place in the text.</param>
/// <param name="Column">The column, counted from 1. Zero when the problem has no place in the text.</param>
[PublicAPI]
public sealed record TemplateError(
	TemplateSeverity Severity,
	string Code,
	string Message,
	string? Source,
	int Line,
	int Column
)
{
	/// <summary>Formats the problem as <c>source:line:column: error T005: message</c>.</summary>
	public override string ToString()
	{
		string place =
			Line > 0 ? $"{Source ?? "template"}:{Line}:{Column}: " : $"{Source ?? "library"}: ";
		string severity = Severity == TemplateSeverity.Error ? "error" : "warning";

		return $"{place}{severity} {Code}: {Message}";
	}
}
