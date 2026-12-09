namespace Auxil.Templates;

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
}
