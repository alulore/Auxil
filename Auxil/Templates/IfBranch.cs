using Auxil.Conditions;

namespace Auxil.Templates;

internal sealed class IfBranch
{
	internal IfBranch(Expr? condition, string description, int index, int line, int column)
	{
		Condition = condition;
		Description = description;
		Index = index;
		Line = line;
		Column = column;
	}

	internal Expr? Condition { get; }

	internal string Description { get; }

	internal int Index { get; }

	internal int Line { get; }

	internal int Column { get; }

	internal bool Failed { get; init; }

	internal List<Node> Body { get; } = [];
}
