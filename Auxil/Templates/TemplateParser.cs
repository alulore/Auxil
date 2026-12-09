using Auxil.Conditions;

namespace Auxil.Templates;

internal sealed class TemplateParser
{
	private const int MAX_NESTING = 40;

	private readonly string _text;
	private readonly TemplateSchema _schema;
	private readonly Diagnostics _diagnostics;
	private readonly bool _allowSnippets;
	private int _pos;
	private int _braceDepth;
	private int _optionalDepth;
	private int _ifDepth;
	private int _nesting;
	private bool _pipeEnds;
	private int _markerOpen;
	private int _markerStart;
	private int _markerEnd;

	private TemplateParser(
		string text,
		TemplateSchema schema,
		Diagnostics diagnostics,
		bool allowSnippets
	)
	{
		_text = text;
		_schema = schema;
		_diagnostics = diagnostics;
		_allowSnippets = allowSnippets;
	}

	internal static List<Node> Parse(
		string text,
		TemplateSchema schema,
		Diagnostics diagnostics,
		bool allowSnippets
	)
	{
		TemplateParser parser = new(text, schema, diagnostics, allowSnippets);
		List<Node> nodes = [];
		parser.ParseSequence(nodes);

		return nodes;
	}

	private char Peek(int offset) => _pos + offset < _text.Length ? _text[_pos + offset] : '\0';

	private Terminator ParseSequence(List<Node> nodes)
	{
		TextRun run = new(_diagnostics);

		while (_pos < _text.Length)
		{
			Terminator terminator = Step(_text[_pos], nodes, run);

			if (terminator != Terminator.None)
			{
				run.Flush(nodes);

				return terminator;
			}
		}

		run.Flush(nodes);

		return Terminator.Eof;
	}

	private Terminator Step(char c, List<Node> nodes, TextRun run) =>
		c switch
		{
			'{' => StepOpenBrace(nodes, run),
			'}' => StepCloseBrace(run),
			'[' => StepOpenBracket(nodes, run),
			']' => StepCloseBracket(run),
			'|' when _pipeEnds => Consume(Terminator.Pipe),
			_ => Literal(c, run),
		};

	private Terminator Consume(Terminator terminator)
	{
		_pos++;

		return terminator;
	}

	private Terminator Literal(char c, TextRun run)
	{
		run.Add(c, _pos);
		_pos++;

		return Terminator.None;
	}

	private Terminator EscapedLiteral(char c, TextRun run)
	{
		run.Add(c, _pos);
		_pos += 2;

		return Terminator.None;
	}

	private Terminator StepOpenBrace(List<Node> nodes, TextRun run)
	{
		if (_braceDepth == 0 && Peek(1) == '{')
		{
			return EscapedLiteral('{', run);
		}

		run.Flush(nodes);

		return ParseBrace(nodes);
	}

	private Terminator StepCloseBrace(TextRun run)
	{
		if (_braceDepth > 0)
		{
			return Consume(Terminator.CloseBrace);
		}

		if (Peek(1) == '}')
		{
			return EscapedLiteral('}', run);
		}

		_diagnostics.Error("T001", "unmatched }. Write }} for a literal brace", _pos);
		_pos++;

		return Terminator.None;
	}

	private Terminator StepOpenBracket(List<Node> nodes, TextRun run)
	{
		if (_optionalDepth == 0 && Peek(1) == '[')
		{
			return EscapedLiteral('[', run);
		}

		run.Flush(nodes);

		return ParseOptional(nodes);
	}

	private Terminator StepCloseBracket(TextRun run)
	{
		if (_optionalDepth > 0)
		{
			return Consume(Terminator.CloseBracket);
		}

		if (Peek(1) == ']')
		{
			return EscapedLiteral(']', run);
		}

		_diagnostics.Error("T002", "unmatched ]. Write ]] for a literal bracket", _pos);
		_pos++;

		return Terminator.None;
	}

	private bool TryEnter(int index)
	{
		if (++_nesting <= MAX_NESTING)
		{
			return true;
		}

		_diagnostics.Error(
			"T034",
			$"the template is nested more than {MAX_NESTING} levels deep",
			index
		);
		_pos = _text.Length;

		return false;
	}

	private Terminator ParseOptional(List<Node> nodes)
	{
		int open = _pos;
		_pos++;

		if (!TryEnter(open))
		{
			return Terminator.None;
		}

		(int line, int column) = _diagnostics.Locate(open);
		Node node = Node.Optional(line, column);
		(int ifDepth, bool pipeEnds) = (_ifDepth, _pipeEnds);
		(_ifDepth, _pipeEnds) = (0, false);
		_optionalDepth++;
		Terminator terminator = ParseSequence(node.Children);
		_optionalDepth--;
		(_ifDepth, _pipeEnds) = (ifDepth, pipeEnds);
		_nesting--;
		nodes.Add(node);

		if (terminator == Terminator.CloseBracket)
		{
			return Terminator.None;
		}

		_diagnostics.Error("T004", $"missing ] for the [ at line {line}", open);

		return terminator == Terminator.Eof ? Terminator.None : terminator;
	}

	private Terminator ParseBrace(List<Node> nodes)
	{
		int open = _pos;
		int close = FindBraceEnd(open);

		if (close < 0)
		{
			(int line, _) = _diagnostics.Locate(open);
			_diagnostics.Error("T003", $"missing }} for the {{ at line {line}", open);
			_pos = _text.Length;

			return Terminator.None;
		}

		BraceKind kind = Classify(open + 1, close);

		if (kind == BraceKind.Choice)
		{
			return ParseChoice(nodes, open);
		}

		_pos = close + 1;

		return kind switch
		{
			BraceKind.Snippet => AddSnippet(nodes, open, close),
			BraceKind.If => ParseIf(nodes, open, close),
			BraceKind.ElseIf or BraceKind.Else or BraceKind.End => Marker(kind, open, close),
			BraceKind.BadMarker => BadMarker(open, close),
			_ => AddSlot(nodes, open, close),
		};
	}

	private Terminator AddSlot(List<Node> nodes, int open, int close)
	{
		SlotRef? reference = SlotParser.Parse(_text, open + 1, close, _schema, _diagnostics);
		(int line, int column) = _diagnostics.Locate(open);
		nodes.Add(
			reference is null ? Node.BadSlot(line, column) : Node.Slot(reference, line, column)
		);

		return Terminator.None;
	}

	private Terminator AddSnippet(List<Node> nodes, int open, int close)
	{
		string name = _text[(open + 2)..close].Trim();

		if (!_allowSnippets)
		{
			_diagnostics.Error(
				"T030",
				$"{{>{name}}} needs a TemplateLibrary; snippets cannot be used in a single template",
				open
			);
		}
		else if (!TemplateSyntax.IsTemplateName(name))
		{
			_diagnostics.Error(
				"T007",
				$"\"{name}\" is not a valid snippet name. Write {{>name}}",
				open
			);
		}
		else
		{
			(int line, int column) = _diagnostics.Locate(open);
			nodes.Add(Node.Snippet(name, line, column));
		}

		return Terminator.None;
	}

	private Terminator BadMarker(int open, int close)
	{
		string word = _text[(open + 1)..close].Trim();

		_diagnostics.Error(
			"T007",
			$"{{{word}}} is not valid; {{else}} and {{end}} take nothing after them",
			open
		);

		return Terminator.None;
	}

	private Terminator Marker(BraceKind kind, int open, int close)
	{
		if (_ifDepth == 0)
		{
			string name = kind switch
			{
				BraceKind.Else => "{else}",
				BraceKind.ElseIf => "{else if}",
				_ => "{end}",
			};
			_diagnostics.Error(
				kind == BraceKind.End ? "T015" : "T014",
				$"{name} without {{if}}",
				open
			);

			return Terminator.None;
		}

		(_markerOpen, _markerStart, _markerEnd) = (open, open + 1, close);

		return kind switch
		{
			BraceKind.Else => Terminator.Else,
			BraceKind.ElseIf => Terminator.ElseIf,
			_ => Terminator.End,
		};
	}

	private Terminator ParseChoice(List<Node> nodes, int open)
	{
		_pos = open + 1;

		if (!TryEnter(open))
		{
			return Terminator.None;
		}

		(int line, int column) = _diagnostics.Locate(open);
		Node node = Node.Choice(line, column);
		(int ifDepth, bool pipeEnds) = (_ifDepth, _pipeEnds);
		(_ifDepth, _pipeEnds) = (0, true);
		_braceDepth++;
		Terminator terminator = ParseOptions(node);
		_braceDepth--;
		(_ifDepth, _pipeEnds) = (ifDepth, pipeEnds);
		_nesting--;
		nodes.Add(node);

		if (terminator == Terminator.CloseBrace)
		{
			return Terminator.None;
		}

		_diagnostics.Error("T003", $"missing }} for the {{ at line {line}", open);

		return terminator == Terminator.Eof ? Terminator.None : terminator;
	}

	private Terminator ParseOptions(Node choice)
	{
		while (true)
		{
			int start = _pos;
			List<Node> option = [];
			Terminator terminator = ParseSequence(option);
			choice.Options.Add(option);

			if (option.Count == 0)
			{
				_diagnostics.Error(
					"T012",
					"empty option in a choice. Remove the extra | or add text",
					start
				);
			}

			if (terminator != Terminator.Pipe)
			{
				return terminator;
			}
		}
	}

	private Terminator ParseIf(List<Node> nodes, int open, int close)
	{
		if (!TryEnter(open))
		{
			return Terminator.None;
		}

		(int line, int column) = _diagnostics.Locate(open);
		Node node = Node.If(line, column);
		IfBranch first = StartBranch(open, open + 1, close, false, 1);
		(int ifDepth, bool pipeEnds) = (_ifDepth, _pipeEnds);
		Terminator terminator = RunBranches(node, first, line);
		(_ifDepth, _pipeEnds) = (ifDepth, pipeEnds);
		_nesting--;
		nodes.Add(node);

		return terminator;
	}

	private Terminator RunBranches(Node node, IfBranch first, int line)
	{
		IfBranch? branch = first;
		bool sawElse = false;

		while (true)
		{
			List<Node> body = [];
			_ifDepth++;
			Terminator terminator = ParseSequence(body);
			_ifDepth--;

			if (branch is not null)
			{
				branch.Body.AddRange(body);
				CheckBranch(node, branch);
			}

			if (terminator == Terminator.End)
			{
				return Terminator.None;
			}

			if (terminator is not (Terminator.Else or Terminator.ElseIf))
			{
				_diagnostics.Error("T016", $"missing {{end}} for {{if}} at line {line}", _pos);

				return terminator == Terminator.Eof ? Terminator.None : terminator;
			}

			sawElse |= branch is { Condition: null };
			branch = NextBranch(terminator, sawElse);
		}
	}

	private IfBranch? NextBranch(Terminator terminator, bool sawElse)
	{
		if (sawElse)
		{
			_diagnostics.Error(
				"T017",
				terminator == Terminator.Else
					? "{else} after {else}; an if can only have one {else}"
					: "{else if} after {else}; the {else} must come last",
				_markerOpen
			);

			return null;
		}

		return StartBranch(_markerOpen, _markerStart, _markerEnd, terminator == Terminator.Else, 2);
	}

	private IfBranch StartBranch(int open, int start, int end, bool isElse, int wordCount)
	{
		(int line, int column) = _diagnostics.Locate(open);

		if (isElse)
		{
			return new IfBranch(null, "else", open, line, column);
		}

		int begin = start;

		for (int i = 0; i < wordCount; i++)
		{
			begin = ReadWord(begin, end).End;
		}

		Expr? condition = ParseCondition(begin, end);
		string keyword = wordCount == 1 ? "if" : "else if";

		return new IfBranch(
			condition ?? Expr.Constant(false),
			$"{keyword} {_text[begin..end].Trim()}",
			open,
			line,
			column
		)
		{
			Failed = condition is null,
		};
	}

	private Expr? ParseCondition(int start, int end)
	{
		if (_text.AsSpan(start, end - start).Trim().IsEmpty)
		{
			_diagnostics.Error(
				"T019",
				"the condition is missing; write {if tired} or {if mood > 0.5}",
				start
			);

			return null;
		}

		return ExpressionParser.Parse(_text, start, end, _schema.Conditions, _diagnostics);
	}

	private void CheckBranch(Node node, IfBranch branch)
	{
		if (!branch.Failed && branch.Body.All(IsBlank))
		{
			_diagnostics.Warning(
				"T018",
				$"the body of {{{branch.Description}}} is empty",
				branch.Index
			);
		}

		IfBranch? repeated = node.Branches.FirstOrDefault(earlier =>
			earlier is { Condition: not null, Failed: false }
			&& branch.Condition is not null
			&& Expr.Same(earlier.Condition, branch.Condition)
		);

		if (repeated is not null && !branch.Failed)
		{
			_diagnostics.Warning(
				"T026",
				$"{{{branch.Description}}} repeats the condition from line {repeated.Line}, so this branch can never run",
				branch.Index
			);
		}

		node.Branches.Add(branch);
	}

	private static bool IsBlank(Node node) =>
		node.Kind == NodeKind.Text && string.IsNullOrWhiteSpace(node.Text);

	private int FindBraceEnd(int open)
	{
		bool conditional = HeadIsCondition(open + 1);
		int depth = 1;

		for (int i = open + 1; i < _text.Length; i++)
		{
			char c = _text[i];

			if (c == '"')
			{
				i = SkipQuote(i, conditional);
			}
			else if (c == '{')
			{
				depth++;
			}
			else if (c == '}' && --depth == 0)
			{
				return i;
			}
		}

		return -1;
	}

	private int SkipQuote(int index, bool always)
	{
		int close = ArgumentQuoteEnd(index);

		if (close >= 0)
		{
			return close;
		}

		if (!always)
		{
			return index;
		}

		int end = _text.IndexOf('"', index + 1, StringComparison.Ordinal);

		return end < 0 ? _text.Length : end;
	}

	private int ArgumentQuoteEnd(int index)
	{
		int before = index - 1;

		while (before >= 0 && char.IsWhiteSpace(_text[before]))
		{
			before--;
		}

		if (before < 0 || _text[before] is not ('(' or ','))
		{
			return -1;
		}

		return _text.IndexOf('"', index + 1, StringComparison.Ordinal);
	}

	private bool HeadIsCondition(int start)
	{
		(string word, int after) = ReadWord(start, _text.Length);

		return word == "if" || (word == "else" && ReadWord(after, _text.Length).Word == "if");
	}

	private (string Word, int End) ReadWord(int start, int end)
	{
		int i = start;

		while (i < end && char.IsWhiteSpace(_text[i]))
		{
			i++;
		}

		int from = i;

		while (i < end && TemplateSyntax.IsIdentifierPart(_text[i]))
		{
			i++;
		}

		return (_text[from..i], i);
	}

	private BraceKind Classify(int start, int end)
	{
		(string word, int after) = ReadWord(start, end);
		string rest = _text[after..end].Trim();
		int first = start;

		while (first < end && char.IsWhiteSpace(_text[first]))
		{
			first++;
		}

		if (first < end && _text[first] == '>')
		{
			return BraceKind.Snippet;
		}

		return word switch
		{
			"if" when after >= end || char.IsWhiteSpace(_text[after]) => BraceKind.If,
			"else" or "end" => ClassifyMarker(word, rest, after, end),
			_ => HasTopLevelPipe(start, end) ? BraceKind.Choice : BraceKind.Slot,
		};
	}

	private BraceKind ClassifyMarker(string word, string rest, int after, int end)
	{
		if (rest.Length == 0)
		{
			return word == "end" ? BraceKind.End : BraceKind.Else;
		}

		bool isElseIf = word == "else" && ReadWord(after, end).Word == "if";

		return isElseIf ? BraceKind.ElseIf : BraceKind.BadMarker;
	}

	private bool HasTopLevelPipe(int start, int end)
	{
		int braces = 0;
		int brackets = 0;

		for (int i = start; i < end; i++)
		{
			char c = _text[i];

			if (c == '"' && ArgumentQuoteEnd(i) is int quoteEnd and >= 0 && quoteEnd < end)
			{
				i = quoteEnd;
				continue;
			}

			if (c == '|' && braces == 0 && brackets == 0)
			{
				return true;
			}

			braces +=
				c == '{' ? 1
				: c == '}' ? -1
				: 0;
			brackets +=
				c == '[' ? 1
				: c == ']' && brackets > 0 ? -1
				: 0;
		}

		return false;
	}
}
