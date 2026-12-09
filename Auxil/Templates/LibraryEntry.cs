namespace Auxil.Templates;

internal sealed class LibraryEntry
{
	internal LibraryEntry(string name, List<Node> nodes, List<TemplateError> parseErrors)
	{
		Name = name;
		Nodes = nodes;
		ParseErrors = parseErrors;
		Broken = parseErrors.Any(error => error.Severity == TemplateSeverity.Error);
	}

	internal string Name { get; }

	internal List<Node> Nodes { get; }

	internal List<TemplateError> ParseErrors { get; }

	internal bool Broken { get; set; }

	internal bool InCycle { get; set; }

	internal bool ParseFailed => ParseErrors.Any(error => error.Severity == TemplateSeverity.Error);
}
