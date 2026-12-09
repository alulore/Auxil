namespace Auxil.Conditions;

internal sealed class Expr
{
	private static readonly Expr[] None = [];

	private readonly Expr[] _operands;

	private Expr(ExprKind kind, Expr[] operands, int slot, int otherSlot, CompareOp op)
	{
		Kind = kind;
		_operands = operands;
		Slot = slot;
		OtherSlot = otherSlot;
		Op = op;
	}

	internal ExprKind Kind { get; }

	internal int Slot { get; }

	internal int OtherSlot { get; }

	internal CompareOp Op { get; }

	internal double Number { get; private init; }

	internal string Text { get; private init; } = string.Empty;

	internal bool Value { get; private init; }

	internal double[] Numbers { get; private init; } = [];

	internal string[] Texts { get; private init; } = [];

	internal ConditionFunctionInfo? Function { get; private init; }

	internal CallArg[] Arguments { get; private init; } = [];

	internal IReadOnlyList<Expr> Operands => _operands;

	internal static Expr Constant(bool value) =>
		new(ExprKind.Constant, None, -1, -1, CompareOp.Equal) { Value = value };

	internal static Expr Flag(int slot) => new(ExprKind.Flag, None, slot, -1, CompareOp.Equal);

	internal static Expr Not(Expr operand) => new(ExprKind.Not, [operand], -1, -1, CompareOp.Equal);

	internal static Expr And(Expr left, Expr right) =>
		new(ExprKind.And, [left, right], -1, -1, CompareOp.Equal);

	internal static Expr Or(Expr left, Expr right) =>
		new(ExprKind.Or, [left, right], -1, -1, CompareOp.Equal);

	internal static Expr NumberToLiteral(int slot, CompareOp op, double number) =>
		new(ExprKind.NumberToLiteral, None, slot, -1, op) { Number = number };

	internal static Expr NumberToSlot(int slot, CompareOp op, int otherSlot) =>
		new(ExprKind.NumberToSlot, None, slot, otherSlot, op);

	internal static Expr TextToLiteral(int slot, CompareOp op, string text) =>
		new(ExprKind.TextToLiteral, None, slot, -1, op) { Text = text };

	internal static Expr TextToSlot(int slot, CompareOp op, int otherSlot) =>
		new(ExprKind.TextToSlot, None, slot, otherSlot, op);

	internal static Expr NumberIn(int slot, double[] numbers) =>
		new(ExprKind.NumberIn, None, slot, -1, CompareOp.Equal) { Numbers = numbers };

	internal static Expr TextIn(int slot, string[] texts) =>
		new(ExprKind.TextIn, None, slot, -1, CompareOp.Equal) { Texts = texts };

	internal static Expr Call(ConditionFunctionInfo function, CallArg[] arguments) =>
		new(ExprKind.Call, None, -1, -1, CompareOp.Equal)
		{
			Function = function,
			Arguments = arguments,
		};

	internal static bool Same(Expr a, Expr b) =>
		a.Kind == b.Kind
		&& a.Slot == b.Slot
		&& a.OtherSlot == b.OtherSlot
		&& a.Op == b.Op
		&& a.Value == b.Value
		&& a.Number.Equals(b.Number)
		&& string.Equals(a.Text, b.Text, StringComparison.Ordinal)
		&& a.Numbers.SequenceEqual(b.Numbers)
		&& a.Texts.SequenceEqual(b.Texts)
		&& ReferenceEquals(a.Function, b.Function)
		&& a.Arguments.SequenceEqual(b.Arguments)
		&& a._operands.Length == b._operands.Length
		&& a._operands.Zip(b._operands).All(pair => Same(pair.First, pair.Second));

	internal bool Eval(IValueSource values) =>
		Kind switch
		{
			ExprKind.Constant => Value,
			ExprKind.Flag => values.FlagAt(Slot),
			ExprKind.Not => !_operands[0].Eval(values),
			ExprKind.And => _operands[0].Eval(values) && _operands[1].Eval(values),
			ExprKind.Or => _operands[0].Eval(values) || _operands[1].Eval(values),
			ExprKind.NumberToLiteral => CompareNumbers(values.NumberAt(Slot), Number),
			ExprKind.NumberToSlot => CompareNumbers(
				values.NumberAt(Slot),
				values.NumberAt(OtherSlot)
			),
			ExprKind.TextToLiteral => CompareText(values.TextAt(Slot), Text),
			ExprKind.NumberIn => Array.IndexOf(Numbers, values.NumberAt(Slot)) >= 0,
			ExprKind.TextIn => Array.IndexOf(Texts, values.TextAt(Slot)) >= 0,
			ExprKind.Call => Invoke(values),
			_ => CompareText(values.TextAt(Slot), values.TextAt(OtherSlot)),
		};

	private bool Invoke(IValueSource values)
	{
		ConditionFunctionInfo function = Function
			?? throw new InvalidOperationException("A call has a function.");
		ConditionArgument[] arguments = new ConditionArgument[Arguments.Length];

		for (int i = 0; i < arguments.Length; i++)
		{
			CallArg arg = Arguments[i];
			arguments[i] =
				arg.Slot < 0
					? new ConditionArgument(arg.Text, arg.Number, false)
					: arg.Kind switch
					{
						ConditionArgKind.Flag => new ConditionArgument(
							string.Empty,
							0,
							values.FlagAt(arg.Slot)
						),
						ConditionArgKind.Number => new ConditionArgument(
							string.Empty,
							values.NumberAt(arg.Slot),
							false
						),
						_ => new ConditionArgument(values.TextAt(arg.Slot), 0, false),
					};
		}

		return function.Function(values, arguments);
	}

	private bool CompareNumbers(double left, double right) =>
		Op switch
		{
			CompareOp.Equal => left.Equals(right),
			CompareOp.NotEqual => !left.Equals(right),
			CompareOp.Less => left < right,
			CompareOp.LessOrEqual => left <= right,
			CompareOp.Greater => left > right,
			_ => left >= right,
		};

	private bool CompareText(string left, string right) =>
		string.Equals(left, right, StringComparison.Ordinal) == (Op == CompareOp.Equal);
}
