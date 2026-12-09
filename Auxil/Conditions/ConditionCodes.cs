namespace Auxil.Conditions;

internal static class ConditionCodes
{
	internal static string Of(ConditionIssue issue) =>
		issue switch
		{
			ConditionIssue.Syntax => "R001",
			ConditionIssue.TypeMismatch => "R002",
			ConditionIssue.UnknownValue => "R003",
			ConditionIssue.UnknownSlot => "R004",
			ConditionIssue.TooDeep => "R005",
			ConditionIssue.UnknownFunction => "R006",
			ConditionIssue.BadCall => "R007",
			ConditionIssue.AlwaysOrNever => "R008",
			ConditionIssue.OutOfRange => "R009",
			_ => "R010",
		};
}
