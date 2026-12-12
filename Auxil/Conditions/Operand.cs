namespace Auxil.Conditions;

internal sealed class Operand
{
	private Operand(OperandKind kind, int start)
	{
		Kind = kind;
		Start = start;
	}

	internal OperandKind Kind { get; }

	internal int Start { get; }

	internal Expr? Condition { get; private init; }

	internal ConditionSlot? Slot { get; private init; }

	internal double Number { get; private init; }

	internal string Text { get; private init; } = string.Empty;

	internal static Operand OfCondition(Expr condition, int start) =>
		new(OperandKind.Condition, start) { Condition = condition };

	internal static Operand OfSlot(ConditionSlot slot, int start) =>
		new(OperandKind.Slot, start) { Slot = slot };

	internal static Operand OfNumber(double number, int start) =>
		new(OperandKind.Number, start) { Number = number };

	internal static Operand OfText(string text, int start) =>
		new(OperandKind.Text, start) { Text = text };

	internal static Operand OfUnknown(int start) => new(OperandKind.Unknown, start);
}
