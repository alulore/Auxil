namespace Auxil.Templates;

internal sealed class Diagnostics
{
	private readonly List<int> _lineStarts = [0];
	private readonly List<TemplateError> _errors = [];
	private readonly string? _source;

	internal Diagnostics(string text, string? source)
	{
		_source = source;

		for (int i = 0; i < text.Length; i++)
		{
			if (text[i] == '\n')
			{
				_lineStarts.Add(i + 1);
			}
		}
	}

	internal IReadOnlyList<TemplateError> Errors => _errors;

	internal bool HasErrors => _errors.Any(error => error.Severity == TemplateSeverity.Error);

	internal (int Line, int Column) Locate(int index)
	{
		int found = _lineStarts.BinarySearch(index);
		int line = found >= 0 ? found : ~found - 1;

		return (line + 1, index - _lineStarts[line] + 1);
	}

	internal void Error(string code, string message, int index) =>
		Add(TemplateSeverity.Error, code, message, index);

	internal void Warning(string code, string message, int index) =>
		Add(TemplateSeverity.Warning, code, message, index);

	private void Add(TemplateSeverity severity, string code, string message, int index)
	{
		(int line, int column) = Locate(index);
		_errors.Add(new TemplateError(severity, code, message, _source, line, column));
	}
}
