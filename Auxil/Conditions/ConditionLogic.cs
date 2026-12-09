namespace Auxil.Conditions;

internal static class ConditionLogic
{
	internal static string Symbol(CompareOp op) =>
		op switch
		{
			CompareOp.Equal => "==",
			CompareOp.NotEqual => "!=",
			CompareOp.Less => "<",
			CompareOp.LessOrEqual => "<=",
			CompareOp.Greater => ">",
			_ => ">=",
		};

	internal static CompareOp Flip(CompareOp op) =>
		op switch
		{
			CompareOp.Less => CompareOp.Greater,
			CompareOp.LessOrEqual => CompareOp.GreaterOrEqual,
			CompareOp.Greater => CompareOp.Less,
			CompareOp.GreaterOrEqual => CompareOp.LessOrEqual,
			_ => op,
		};

	internal static void CheckNumber(
		ConditionSlot slot,
		CompareOp op,
		double literal,
		IConditionSink diagnostics,
		int index
	)
	{
		string text = $"{slot.Name} {Symbol(op)} {ConditionSyntax.FormatNumber(literal)}";

		if (literal < slot.Min || literal > slot.Max)
		{
			diagnostics.Warning(
				ConditionIssue.OutOfRange,
				$"{ConditionSyntax.FormatNumber(literal)} is outside the range of {slot.Name} ({Range(slot)})",
				index
			);
		}
		else if (NeverTrue(slot, op, literal))
		{
			diagnostics.Warning(
				ConditionIssue.AlwaysOrNever,
				$"{text} can never be true: {slot.Name} {Bounds(slot)}",
				index
			);
		}
		else if (AlwaysTrue(slot, op, literal))
		{
			diagnostics.Warning(
				ConditionIssue.AlwaysOrNever,
				$"{text} is always true: {slot.Name} {Bounds(slot)}",
				index
			);
		}
	}

	internal static void CheckCondition(
		Expr condition,
		IReadOnlyList<ConditionSlot> slots,
		IConditionSink diagnostics,
		int index
	) => Visit(condition, ExprKind.Constant, slots, diagnostics, index);

	internal static string Describe(Expr expr, IReadOnlyList<ConditionSlot> slots) =>
		expr.Kind switch
		{
			ExprKind.Constant => expr.Value ? "true" : "false",
			ExprKind.Flag => slots[expr.Slot].Name,
			ExprKind.Not => $"not {Wrap(expr.Operands[0], slots)}",
			ExprKind.And => $"{Wrap(expr.Operands[0], slots)} and {Wrap(expr.Operands[1], slots)}",
			ExprKind.Or => $"{Wrap(expr.Operands[0], slots)} or {Wrap(expr.Operands[1], slots)}",
			ExprKind.NumberToLiteral =>
				$"{slots[expr.Slot].Name} {Symbol(expr.Op)} {ConditionSyntax.FormatNumber(expr.Number)}",
			ExprKind.TextToLiteral => $"{slots[expr.Slot].Name} {Symbol(expr.Op)} \"{expr.Text}\"",
			ExprKind.NumberIn =>
				$"{slots[expr.Slot].Name} in [{string.Join(", ", expr.Numbers.Select(ConditionSyntax.FormatNumber))}]",
			ExprKind.TextIn =>
				$"{slots[expr.Slot].Name} in [{string.Join(", ", expr.Texts.Select(text => $"\"{text}\""))}]",
			ExprKind.Call => DescribeCall(expr, slots),
			_ => $"{slots[expr.Slot].Name} {Symbol(expr.Op)} {slots[expr.OtherSlot].Name}",
		};

	internal static string ToText(Expr expr, IReadOnlyList<ConditionSlot> slots) =>
		expr.Kind switch
		{
			ExprKind.Not when IsMembership(expr.Operands[0]) => NotIn(expr.Operands[0], slots),
			ExprKind.Not => $"not {Group(expr.Operands[0], slots, ExprKind.Not)}",
			ExprKind.And => string.Join(
				" and ",
				Flatten(expr, ExprKind.And).Select(operand => Group(operand, slots, ExprKind.And))
			),
			ExprKind.Or => string.Join(
				" or ",
				Flatten(expr, ExprKind.Or).Select(operand => Group(operand, slots, ExprKind.Or))
			),
			_ => Describe(expr, slots),
		};

	private static string NotIn(Expr membership, IReadOnlyList<ConditionSlot> slots)
	{
		string text = Describe(membership, slots);

		return text.Insert(slots[membership.Slot].Name.Length, " not");
	}

	private static bool IsMembership(Expr expr) =>
		expr.Kind is ExprKind.NumberIn or ExprKind.TextIn;

	private static string Group(Expr expr, IReadOnlyList<ConditionSlot> slots, ExprKind parent)
	{
		bool simple =
			expr.Kind is ExprKind.Flag or ExprKind.Constant or ExprKind.Call
			|| (expr.Kind == ExprKind.Not && !IsMembership(expr.Operands[0]));
		bool wrap =
			parent == ExprKind.Not ? !simple : expr.Kind == ExprKind.Or && parent == ExprKind.And;

		return wrap ? $"({ToText(expr, slots)})" : ToText(expr, slots);
	}

	private static List<Expr> Flatten(Expr expr, ExprKind kind)
	{
		List<Expr> operands = [];
		Flatten(expr, kind, operands);

		return operands;
	}

	private static string DescribeCall(Expr expr, IReadOnlyList<ConditionSlot> slots)
	{
		ConditionFunctionInfo function = expr.Function
			?? throw new InvalidOperationException("A call has a function.");
		IEnumerable<string> arguments = expr.Arguments.Select(arg =>
			arg switch
			{
				{ Slot: >= 0 } => slots[arg.Slot].Name,
				{ Kind: ConditionArgKind.Number } => ConditionSyntax.FormatNumber(arg.Number),
				{ Kind: ConditionArgKind.OneOf } => arg.Text,
				_ => $"\"{arg.Text}\"",
			}
		);

		return $"{function.Name}({string.Join(", ", arguments)})";
	}

	private static string Wrap(Expr expr, IReadOnlyList<ConditionSlot> slots) =>
		expr.Kind is ExprKind.And or ExprKind.Or
			? $"({Describe(expr, slots)})"
			: Describe(expr, slots);

	private static string Bounds(ConditionSlot slot) =>
		(slot.Min, slot.Max) switch
		{
			(double, double) => $"only goes from {Range(slot)}",
			_ => $"is {Range(slot)}",
		};

	private static string Range(ConditionSlot slot) =>
		(slot.Min, slot.Max) switch
		{
			(double min, double max) =>
				$"{ConditionSyntax.FormatNumber(min)} to {ConditionSyntax.FormatNumber(max)}",
			(double min, null) => $"at least {ConditionSyntax.FormatNumber(min)}",
			(null, double max) => $"at most {ConditionSyntax.FormatNumber(max)}",
			_ => "any number",
		};

	private static bool NeverTrue(ConditionSlot slot, CompareOp op, double literal) =>
		op switch
		{
			CompareOp.Greater => literal >= slot.Max,
			CompareOp.Less => literal <= slot.Min,
			_ => false,
		};

	private static bool AlwaysTrue(ConditionSlot slot, CompareOp op, double literal) =>
		op switch
		{
			CompareOp.GreaterOrEqual => literal <= slot.Min,
			CompareOp.LessOrEqual => literal >= slot.Max,
			_ => false,
		};

	private static void Visit(
		Expr expr,
		ExprKind parent,
		IReadOnlyList<ConditionSlot> slots,
		IConditionSink diagnostics,
		int index
	)
	{
		if (expr.Kind is ExprKind.And or ExprKind.Or && parent != expr.Kind)
		{
			CheckChain(expr, slots, diagnostics, index);
		}

		foreach (Expr operand in expr.Operands)
		{
			Visit(operand, expr.Kind, slots, diagnostics, index);
		}
	}

	private static void CheckChain(
		Expr chain,
		IReadOnlyList<ConditionSlot> slots,
		IConditionSink diagnostics,
		int index
	)
	{
		List<Expr> operands = [];
		Flatten(chain, chain.Kind, operands);

		Expr? opposite = operands
			.Where(operand => operand.Kind == ExprKind.Not)
			.Select(operand => operand.Operands[0])
			.FirstOrDefault(inner => operands.Any(other => Expr.Same(other, inner)));

		if (opposite is null)
		{
			return;
		}

		string name = Describe(opposite, slots);
		string message =
			chain.Kind == ExprKind.And
				? $"this condition can never be true: it needs {name} and not {name} at once"
				: $"this condition is always true: it contains {name} or not {name}";

		diagnostics.Warning(ConditionIssue.Contradiction, message, index);
	}

	private static void Flatten(Expr expr, ExprKind kind, List<Expr> into)
	{
		if (expr.Kind == kind)
		{
			foreach (Expr operand in expr.Operands)
			{
				Flatten(operand, kind, into);
			}
		}
		else
		{
			into.Add(expr);
		}
	}
}
