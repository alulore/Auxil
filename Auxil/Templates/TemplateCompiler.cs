using Auxil.Conditions;

namespace Auxil.Templates;

internal sealed class TemplateCompiler
{
	private const int MAX_SNIPPET_DEPTH = 64;
	private const int MAX_OPS = 100_000;

	private readonly List<Op> _ops = [];
	private readonly List<string> _texts = [];
	private readonly List<SlotRef> _refs = [];
	private readonly List<Expr> _exprs = [];
	private readonly List<DimKey[]> _optionals = [];
	private readonly List<ChoiceInfo> _choices = [];
	private readonly List<BranchInfo> _branches = [];
	private readonly List<DimKey> _dims = [];
	private readonly List<DimKey> _unguarded = [];
	private readonly List<(int First, int Second)> _pairs = [];
	private readonly Dictionary<int, List<double>> _numbers = [];
	private readonly Dictionary<int, List<string>> _strings = [];
	private readonly Func<string, List<Node>?> _resolve;
	private readonly List<TemplateError> _errors;
	private readonly string _name;
	private readonly string? _source;
	private int _optionalDepth;
	private int _snippetDepth;
	private bool _stopped;
	private Node? _expanding;

	private TemplateCompiler(
		string name,
		string? source,
		Func<string, List<Node>?> resolve,
		List<TemplateError> errors
	)
	{
		_name = name;
		_source = source;
		_resolve = resolve;
		_errors = errors;
	}

	internal static TemplateProgram Compile(
		List<Node> nodes,
		string name,
		string? source,
		Func<string, List<Node>?> resolve,
		List<TemplateError> errors
	)
	{
		TemplateCompiler compiler = new(name, source, resolve, errors);
		compiler.EmitNodes(nodes);

		return compiler.Build();
	}

	private TemplateProgram Build() =>
		new()
		{
			Ops = [.. _ops],
			Texts = [.. _texts],
			Refs = [.. _refs],
			Exprs = [.. _exprs],
			Optionals = [.. _optionals],
			Choices = [.. _choices],
			Branches = [.. _branches],
			Dims = [.. _dims],
			Unguarded = [.. _unguarded.Distinct()],
			Pairs = [.. _pairs.Distinct()],
			NumberLiterals = _numbers.ToDictionary(
				pair => pair.Key,
				pair => pair.Value.Distinct().ToArray()
			),
			TextLiterals = _strings.ToDictionary(
				pair => pair.Key,
				pair => pair.Value.Distinct().ToArray()
			),
		};

	private int Emit(OpCode code, int a = 0, int b = 0, int c = 0)
	{
		_ops.Add(new Op(code, a, b, c));

		return _ops.Count - 1;
	}

	private void Patch(int at, int a, int b)
	{
		Op op = _ops[at];
		_ops[at] = op with { A = a < 0 ? op.A : a, B = b < 0 ? op.B : b };
	}

	private void EmitNodes(List<Node> nodes)
	{
		foreach (Node node in nodes.TakeWhile(_ => !_stopped))
		{
			EmitNode(node);
		}
	}

	private void EmitNode(Node node)
	{
		switch (node.Kind)
		{
			case NodeKind.Text:
				_texts.Add(node.Text);
				Emit(OpCode.Text, _texts.Count - 1);
				break;
			case NodeKind.Slot:
				EmitSlot(node);
				break;
			case NodeKind.BadSlot:
				break;
			case NodeKind.Choice:
				EmitChoice(node);
				break;
			case NodeKind.Optional:
				EmitOptional(node);
				break;
			case NodeKind.If:
				EmitIf(node);
				break;
			default:
				EmitSnippet(node);
				break;
		}
	}

	private void EmitSlot(Node node)
	{
		SlotRef reference = node.Ref
			?? throw new InvalidOperationException("A slot node has a reference.");
		_refs.Add(reference);
		Emit(OpCode.Slot, _refs.Count - 1);
		AddDim(reference.Key);

		foreach (
			TransformArg arg in reference
				.Calls.SelectMany(call => call.Args)
				.Where(arg => arg.Slot >= 0)
		)
		{
			AddDim(new DimKey(arg.Slot, -1));
		}

		if (_optionalDepth == 0)
		{
			_unguarded.Add(reference.Key);
		}
	}

	private void AddDim(DimKey key)
	{
		if (!_dims.Contains(key))
		{
			_dims.Add(key);
		}
	}

	private void EmitSnippet(Node node)
	{
		List<Node>? body = _resolve(node.Text);

		if (body is null)
		{
			return;
		}

		if (_snippetDepth == 0)
		{
			_expanding = node;
		}

		if (_snippetDepth >= MAX_SNIPPET_DEPTH || _ops.Count > MAX_OPS)
		{
			Overflow();

			return;
		}

		_snippetDepth++;
		EmitNodes(body);
		_snippetDepth--;
	}

	private void Overflow()
	{
		if (!_stopped && _expanding is Node at)
		{
			_errors.Add(
				new TemplateError(
					TemplateSeverity.Error,
					"T039",
					$"the snippets in this template are nested more than {MAX_SNIPPET_DEPTH} levels deep or expand to more than {MAX_OPS} parts",
					_source,
					at.Line,
					at.Column
				)
			);
		}

		_stopped = true;
	}

	private void EmitChoice(Node node)
	{
		int index = _choices.Count;
		int[] starts = new int[node.Options.Count];
		_choices.Add(new ChoiceInfo($"{_source ?? _name}#{index}", starts));
		Emit(OpCode.Choice, index);
		List<int> endJumps = [];

		for (int i = 0; i < node.Options.Count; i++)
		{
			starts[i] = _ops.Count;
			EmitNodes(node.Options[i]);
			endJumps.Add(Emit(OpCode.Jump, -1));
		}

		foreach (int jump in endJumps)
		{
			Patch(jump, _ops.Count, -1);
		}
	}

	private void EmitOptional(Node node)
	{
		List<DimKey> keys = [];
		CollectKeys(node.Children, keys, []);

		if (keys.Count == 0 && _snippetDepth == 0)
		{
			_errors.Add(
				new TemplateError(
					TemplateSeverity.Error,
					"T013",
					"this optional [ ] has no slot inside, so it would always be shown. Put a slot in it or remove the brackets",
					_source,
					node.Line,
					node.Column
				)
			);
		}

		_optionals.Add([.. keys.Where(key => key.Slot >= 0)]);
		int at = Emit(OpCode.OptionalStart, _optionals.Count - 1, -1);
		_optionalDepth++;
		EmitNodes(node.Children);
		_optionalDepth--;
		Patch(at, -1, _ops.Count);
	}

	private void CollectKeys(List<Node> nodes, List<DimKey> keys, HashSet<string> seen)
	{
		foreach (Node node in nodes)
		{
			CollectNodeKeys(node, keys, seen);
		}
	}

	private void CollectNodeKeys(Node node, List<DimKey> keys, HashSet<string> seen)
	{
		switch (node.Kind)
		{
			case NodeKind.Slot:
				AddKeys(node.Ref, keys);
				break;
			case NodeKind.BadSlot:
				AddOnce(keys, new DimKey(-1, -1));
				break;
			case NodeKind.Optional:
				CollectKeys(node.Children, keys, seen);
				break;
			case NodeKind.Choice:
				node.Options.ForEach(option => CollectKeys(option, keys, seen));
				break;
			case NodeKind.If:
				node.Branches.ForEach(branch => CollectKeys(branch.Body, keys, seen));
				break;
			case NodeKind.Snippet:
				CollectSnippetKeys(node, keys, seen);
				break;
			default:
				break;
		}
	}

	private void CollectSnippetKeys(Node node, List<DimKey> keys, HashSet<string> seen)
	{
		if (_resolve(node.Text) is not List<Node> body)
		{
			AddOnce(keys, new DimKey(-1, -1));
		}
		else if (seen.Add(node.Text))
		{
			CollectKeys(body, keys, seen);
		}
	}

	private static void AddKeys(SlotRef? reference, List<DimKey> keys)
	{
		if (reference is null)
		{
			return;
		}

		AddOnce(keys, reference.Key);

		foreach (
			TransformArg arg in reference
				.Calls.SelectMany(call => call.Args)
				.Where(arg => arg.Slot >= 0)
		)
		{
			AddOnce(keys, new DimKey(arg.Slot, -1));
		}
	}

	private static void AddOnce(List<DimKey> keys, DimKey key)
	{
		if (!keys.Contains(key))
		{
			keys.Add(key);
		}
	}

	private void EmitIf(Node node)
	{
		List<int> endJumps = [];

		for (int i = 0; i < node.Branches.Count; i++)
		{
			IfBranch branch = node.Branches[i];
			_branches.Add(new BranchInfo(branch.Description, branch.Line, branch.Column));
			int id = _branches.Count - 1;

			if (branch.Condition is null)
			{
				Emit(OpCode.Mark, id);
				EmitNodes(branch.Body);
				continue;
			}

			RegisterExpr(branch.Condition);
			_exprs.Add(branch.Condition);
			int at = Emit(OpCode.IfNot, _exprs.Count - 1, -1, id);
			EmitNodes(branch.Body);

			if (i < node.Branches.Count - 1)
			{
				endJumps.Add(Emit(OpCode.Jump, -1));
			}

			Patch(at, -1, _ops.Count);
		}

		foreach (int jump in endJumps)
		{
			Patch(jump, _ops.Count, -1);
		}
	}

	private void RegisterExpr(Expr expr)
	{
		foreach (Expr operand in expr.Operands)
		{
			RegisterExpr(operand);
		}

		switch (expr.Kind)
		{
			case ExprKind.Flag or ExprKind.NumberIn or ExprKind.TextIn:
				AddDim(new DimKey(expr.Slot, -1));
				break;
			case ExprKind.NumberToLiteral:
				AddDim(new DimKey(expr.Slot, -1));
				AddLiteral(_numbers, expr.Slot, expr.Number);
				break;
			case ExprKind.TextToLiteral:
				AddDim(new DimKey(expr.Slot, -1));
				AddLiteral(_strings, expr.Slot, expr.Text);
				break;
			case ExprKind.NumberToSlot or ExprKind.TextToSlot:
				_pairs.Add((expr.Slot, expr.OtherSlot));
				AddDim(new DimKey(expr.Slot, -1));
				AddDim(new DimKey(expr.OtherSlot, -1));
				break;
			default:
				break;
		}
	}

	private static void AddLiteral<T>(Dictionary<int, List<T>> into, int slot, T value)
	{
		if (!into.TryGetValue(slot, out List<T>? list))
		{
			list = [];
			into[slot] = list;
		}

		list.Add(value);
	}
}
