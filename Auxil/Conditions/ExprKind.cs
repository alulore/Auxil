namespace Auxil.Conditions;

internal enum ExprKind
{
	Constant,
	Flag,
	Not,
	And,
	Or,
	NumberToLiteral,
	NumberToSlot,
	TextToLiteral,
	TextToSlot,
	NumberIn,
	TextIn,
	Call,
}
