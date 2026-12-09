namespace Auxil.Conditions;

internal sealed class ConditionDiagnostics : IConditionSink
{
	private readonly List<ConditionError> _errors = [];
	private readonly string? _source;

	internal ConditionDiagnostics(string? source)
	{
		_source = source;
	}

	internal IReadOnlyList<ConditionError> Errors => _errors;

	public string SlotName(string name) => name;

	public void Error(ConditionIssue issue, string message, int index) =>
		Add(ConditionSeverity.Error, issue, message, index);

	public void Warning(ConditionIssue issue, string message, int index) =>
		Add(ConditionSeverity.Warning, issue, message, index);

	private void Add(ConditionSeverity severity, ConditionIssue issue, string message, int index) =>
		_errors.Add(
			new ConditionError(severity, ConditionCodes.Of(issue), message, _source, index)
		);
}
