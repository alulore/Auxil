namespace Auxil.Conditions;

internal enum ConditionIssue
{
	Syntax,
	TypeMismatch,
	UnknownValue,
	UnknownSlot,
	TooDeep,
	UnknownFunction,
	BadCall,
	AlwaysOrNever,
	OutOfRange,
	Contradiction,
}
