using Auxil.Conditions;

namespace Auxil.Formulas;

/// <summary>One part of a parsed formula. Its text puts brackets only where the meaning needs them.</summary>
internal abstract record FormulaNode
{
	/// <summary>How tightly the part holds together: 1 for a sum, 2 for a product, 3 for anything that never needs brackets.</summary>
	protected virtual int Strength => 3;

	internal abstract double Evaluate(FormulaValues values);

	internal abstract string ToText();

	private string ToText(int neededStrength) =>
		Strength < neededStrength ? $"({ToText()})" : ToText();

	internal sealed record Number(double Value, string Text) : FormulaNode
	{
		internal override double Evaluate(FormulaValues values) => Value;

		internal override string ToText() => Text;
	}

	internal sealed record Name(ConditionSlot Slot) : FormulaNode
	{
		internal override double Evaluate(FormulaValues values) => values.At(Slot.Id);

		internal override string ToText() => Slot.Name;
	}

	internal sealed record Negative(FormulaNode Operand) : FormulaNode
	{
		internal override double Evaluate(FormulaValues values) => -Operand.Evaluate(values);

		internal override string ToText() => $"-{Operand.ToText(3)}";
	}

	internal sealed record Operation(char Symbol, FormulaNode Left, FormulaNode Right) : FormulaNode
	{
		protected override int Strength => Symbol is '+' or '-' ? 1 : 2;

		internal override double Evaluate(FormulaValues values)
		{
			double left = Left.Evaluate(values);
			double right = Right.Evaluate(values);

			return Symbol switch
			{
				'+' => left + right,
				'-' => left - right,
				'*' => left * right,
				_ => left / right,
			};
		}

		internal override string ToText() =>
			$"{Left.ToText(Strength)} {Symbol} {Right.ToText(Strength + 1)}";
	}

	internal sealed record Call(FormulaFunctionInfo Function, FormulaNode[] Arguments) : FormulaNode
	{
		internal override double Evaluate(FormulaValues values)
		{
			double[] arguments = new double[Arguments.Length];

			for (int i = 0; i < arguments.Length; i++)
			{
				arguments[i] = Arguments[i].Evaluate(values);
			}

			return Function.Function(arguments);
		}

		internal override string ToText() =>
			$"{Function.Name}({string.Join(", ", Arguments.Select(argument => argument.ToText()))})";
	}
}
