namespace Auxil.Formulas;

internal sealed record FormulaFunctionInfo(
	string Name,
	int MinArguments,
	int MaxArguments,
	FormulaFunction Function
)
{
	internal bool Takes(int count) => count >= MinArguments && count <= MaxArguments;

	internal string Expected() =>
		MaxArguments == int.MaxValue ? $"at least {MinArguments} arguments"
		: MinArguments == 1 ? "1 argument"
		: $"{MinArguments} arguments";
}
