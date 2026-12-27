using Auxil.Maths;

namespace Auxil.Formulas;

/// <summary>The functions every formula can call. Each gives the same result on every machine.</summary>
internal static class FormulaBuiltIns
{
	internal static readonly IReadOnlyDictionary<string, FormulaFunctionInfo> All =
		new FormulaFunctionInfo[]
		{
			new("min", 2, int.MaxValue, Smallest),
			new("max", 2, int.MaxValue, Largest),
			new("clamp", 3, 3, args => Math.Max(args[1], Math.Min(args[2], args[0]))),
			new("round", 1, 1, args => Math.Round(args[0], MidpointRounding.AwayFromZero)),
			new("floor", 1, 1, args => Math.Floor(args[0])),
			new("ceil", 1, 1, args => Math.Ceiling(args[0])),
			new("abs", 1, 1, args => Math.Abs(args[0])),
			new("sqrt", 1, 1, args => Math.Sqrt(args[0])),
			new("pow", 2, 2, args => ExactMath.Pow(args[0], args[1])),
		}.ToDictionary(function => function.Name, StringComparer.Ordinal);

	private static double Smallest(ReadOnlySpan<double> arguments)
	{
		double result = arguments[0];

		foreach (double argument in arguments)
		{
			result = Math.Min(result, argument);
		}

		return result;
	}

	private static double Largest(ReadOnlySpan<double> arguments)
	{
		double result = arguments[0];

		foreach (double argument in arguments)
		{
			result = Math.Max(result, argument);
		}

		return result;
	}
}
