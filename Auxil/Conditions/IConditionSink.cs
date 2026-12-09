namespace Auxil.Conditions;

internal interface IConditionSink
{
	string SlotName(string name);

	void Error(ConditionIssue issue, string message, int index);

	void Warning(ConditionIssue issue, string message, int index);
}
