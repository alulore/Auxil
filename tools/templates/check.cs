#:project ../../Auxil/Auxil.csproj

using System.Text.Json;
using Auxil.Templates;

string[] files = [.. args.Where(arg => !arg.StartsWith("--", StringComparison.Ordinal))];
bool strict = args.Contains("--strict");

if (files.Length != 2)
{
	Console.Error.WriteLine(
		"usage: dotnet run tools/templates/check.cs -- <schema.json> <templates.json> [--strict] [--empty-slots]"
	);

	return 2;
}

TemplateSchema schema;
List<(string Name, string Text)> templates;

try
{
	schema = TemplateSchema.FromJson(File.ReadAllText(files[0]));
	templates = ReadTemplates(files[1]);
}
catch (Exception exception)
	when (exception
			is JsonException
				or ArgumentException
				or IOException
				or InvalidOperationException
	)
{
	Console.Error.WriteLine($"error: {exception.Message}");

	return 1;
}

TemplateLibrary library = new(schema);

foreach ((string name, string text) in templates)
{
	library.Add(name, text);
}

IReadOnlyList<TemplateError> problems = library.Validate();
IReadOnlyList<TemplateCheckIssue> issues = TemplateCheck.Run(
	library,
	new TemplateCheckOptions { ReportEmptySlots = args.Contains("--empty-slots") }
);

foreach (TemplateError problem in problems)
{
	Console.WriteLine(problem);
}

foreach (TemplateCheckIssue issue in issues)
{
	Console.WriteLine(issue);
}

int errors = problems.Count(problem => problem.Severity == TemplateSeverity.Error);
int warnings = problems.Count - errors;
Console.WriteLine(
	$"{templates.Count} templates: {errors} errors, {warnings} warnings, {issues.Count} render issues"
);

return errors > 0 || (strict && (warnings > 0 || issues.Count > 0)) ? 1 : 0;

static List<(string Name, string Text)> ReadTemplates(string path)
{
	using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

	if (document.RootElement.ValueKind != JsonValueKind.Object)
	{
		throw new JsonException(
			"The templates file must be a JSON object: { \"name\": \"text\", ... }."
		);
	}

	return
	[
		.. document
			.RootElement.EnumerateObject()
			.Select(property =>
				property.Value.ValueKind == JsonValueKind.String
					? (property.Name, property.Value.GetString() ?? string.Empty)
					: throw new JsonException($"Template \"{property.Name}\" must be a string.")
			),
	];
}
