namespace Auxil.Conditions;

internal interface IConditionSink
{
	void Error(ConditionIssue issue, string message, int index);

	void Warning(ConditionIssue issue, string message, int index);
}
