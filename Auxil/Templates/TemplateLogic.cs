namespace Auxil.Templates;

internal static class TemplateLogic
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
		SlotInfo slot,
		CompareOp op,
		double literal,
		Diagnostics diagnostics,
		int index
	)
	{
		string text = $"{slot.Name} {Symbol(op)} {TemplateSyntax.FormatNumber(literal)}";

		if (literal < slot.Min || literal > slot.Max)
		{
			diagnostics.Warning(
				"T029",
				$"{TemplateSyntax.FormatNumber(literal)} is outside the range of {slot.Name} ({Range(slot)})",
				index
			);
		}
		else if (NeverTrue(slot, op, literal))
		{
			diagnostics.Warning(
				"T028",
				$"{text} can never be true: {slot.Name} {Bounds(slot)}",
				index
			);
		}
		else if (AlwaysTrue(slot, op, literal))
		{
			diagnostics.Warning(
				"T028",
				$"{text} is always true: {slot.Name} {Bounds(slot)}",
				index
			);
		}
	}

	internal static void CheckCondition(
		Expr condition,
		IReadOnlyList<SlotInfo> slots,
		Diagnostics diagnostics,
		int index
	) => Visit(condition, ExprKind.Constant, slots, diagnostics, index);

	internal static string Describe(Expr expr, IReadOnlyList<SlotInfo> slots) =>
		expr.Kind switch
		{
			ExprKind.Constant => expr.Value ? "true" : "false",
			ExprKind.Flag => slots[expr.Slot].Name,
			ExprKind.Not => $"not {Wrap(expr.Operands[0], slots)}",
			ExprKind.And => $"{Wrap(expr.Operands[0], slots)} and {Wrap(expr.Operands[1], slots)}",
			ExprKind.Or => $"{Wrap(expr.Operands[0], slots)} or {Wrap(expr.Operands[1], slots)}",
			ExprKind.NumberToLiteral =>
				$"{slots[expr.Slot].Name} {Symbol(expr.Op)} {TemplateSyntax.FormatNumber(expr.Number)}",
			ExprKind.TextToLiteral => $"{slots[expr.Slot].Name} {Symbol(expr.Op)} \"{expr.Text}\"",
			_ => $"{slots[expr.Slot].Name} {Symbol(expr.Op)} {slots[expr.OtherSlot].Name}",
		};

	private static string Wrap(Expr expr, IReadOnlyList<SlotInfo> slots) =>
		expr.Kind is ExprKind.And or ExprKind.Or
			? $"({Describe(expr, slots)})"
			: Describe(expr, slots);

	private static string Bounds(SlotInfo slot) =>
		(slot.Min, slot.Max) switch
		{
			(double, double) => $"only goes from {Range(slot)}",
			_ => $"is {Range(slot)}",
		};

	private static string Range(SlotInfo slot) =>
		(slot.Min, slot.Max) switch
		{
			(double min, double max) =>
				$"{TemplateSyntax.FormatNumber(min)} to {TemplateSyntax.FormatNumber(max)}",
			(double min, null) => $"at least {TemplateSyntax.FormatNumber(min)}",
			(null, double max) => $"at most {TemplateSyntax.FormatNumber(max)}",
			_ => "any number",
		};

	private static bool NeverTrue(SlotInfo slot, CompareOp op, double literal) =>
		op switch
		{
			CompareOp.Greater => literal >= slot.Max,
			CompareOp.Less => literal <= slot.Min,
			_ => false,
		};

	private static bool AlwaysTrue(SlotInfo slot, CompareOp op, double literal) =>
		op switch
		{
			CompareOp.GreaterOrEqual => literal <= slot.Min,
			CompareOp.LessOrEqual => literal >= slot.Max,
			_ => false,
		};

	private static void Visit(
		Expr expr,
		ExprKind parent,
		IReadOnlyList<SlotInfo> slots,
		Diagnostics diagnostics,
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
		IReadOnlyList<SlotInfo> slots,
		Diagnostics diagnostics,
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

		diagnostics.Warning("T027", message, index);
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
