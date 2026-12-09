using Auxil.Conditions;

namespace Auxil.Templates;

internal sealed class TemplateProgram
{
	internal required Op[] Ops { get; init; }

	internal required string[] Texts { get; init; }

	internal required SlotRef[] Refs { get; init; }

	internal required Expr[] Exprs { get; init; }

	internal required DimKey[][] Optionals { get; init; }

	internal required ChoiceInfo[] Choices { get; init; }

	internal required BranchInfo[] Branches { get; init; }

	internal required DimKey[] Dims { get; init; }

	internal required DimKey[] Unguarded { get; init; }

	internal required (int First, int Second)[] Pairs { get; init; }

	internal required Dictionary<int, double[]> NumberLiterals { get; init; }

	internal required Dictionary<int, string[]> TextLiterals { get; init; }
}
