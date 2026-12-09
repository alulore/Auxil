namespace Auxil.Conditions;

internal readonly record struct CallArg(
	ConditionArgKind Kind,
	int Slot,
	string Text,
	double Number
);
