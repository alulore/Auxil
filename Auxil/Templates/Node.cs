namespace Auxil.Templates;

internal sealed class Node
{
	private Node(NodeKind kind, string text, int line, int column)
	{
		Kind = kind;
		Text = text;
		Line = line;
		Column = column;
	}

	internal NodeKind Kind { get; }

	internal string Text { get; }

	internal int Line { get; }

	internal int Column { get; }

	internal SlotRef? Ref { get; private init; }

	internal List<Node> Children { get; } = [];

	internal List<List<Node>> Options { get; } = [];

	internal List<IfBranch> Branches { get; } = [];

	internal static Node Literal(string text, int line, int column) =>
		new(NodeKind.Text, text, line, column);

	internal static Node Slot(SlotRef slotRef, int line, int column) =>
		new(NodeKind.Slot, string.Empty, line, column) { Ref = slotRef };

	internal static Node BadSlot(int line, int column) =>
		new(NodeKind.BadSlot, string.Empty, line, column);

	internal static Node Choice(int line, int column) =>
		new(NodeKind.Choice, string.Empty, line, column);

	internal static Node Optional(int line, int column) =>
		new(NodeKind.Optional, string.Empty, line, column);

	internal static Node If(int line, int column) => new(NodeKind.If, string.Empty, line, column);

	internal static Node Snippet(string name, int line, int column) =>
		new(NodeKind.Snippet, name, line, column);
}
