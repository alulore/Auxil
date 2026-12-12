using Auxil.Common.Text;

namespace Auxil.Conditions;

internal sealed class ExpressionParser
{
	private const int MAX_DEPTH = 24;

	private readonly List<Token> _tokens;
	private readonly ConditionSchema _schema;
	private readonly IConditionSink _diagnostics;
	private int _index;
	private int _depth;
	private bool _failed;
	private bool _unknownName;

	private ExpressionParser(
		string text,
		int start,
		int end,
		ConditionSchema schema,
		IConditionSink diagnostics
	)
	{
		_tokens = ExpressionTokenizer.Tokenize(text, start, end);
		_schema = schema;
		_diagnostics = diagnostics;
	}

	private Token Current => _tokens[_index];

	internal static Expr? Parse(
		string text,
		int start,
		int end,
		ConditionSchema schema,
		IConditionSink diagnostics
	)
	{
		ExpressionParser parser = new(text, start, end, schema, diagnostics);
		Expr? expr = parser.ParseOr();

		if (expr is not null && parser.Current.Kind == TokenKind.Bad)
		{
			parser.FailBad(parser.Current);
		}
		else if (expr is not null && parser.Current.Kind != TokenKind.End)
		{
			parser.Fail(
				ConditionIssue.Syntax,
				$"unexpected \"{parser.Current.Text}\" in the condition",
				parser.Current.Start
			);
		}
		if (parser._failed || parser._unknownName || expr is null)
		{
			return null;
		}

		ConditionLogic.CheckCondition(expr, schema.SlotList, diagnostics, parser._tokens[0].Start);

		return expr;
	}

	private Expr? ParseOr()
	{
		Expr? left = ParseAnd();

		while (left is not null && IsWord("or"))
		{
			_index++;
			Expr? right = ParseAnd();
			left = right is null ? null : Expr.Or(left, right);
		}

		return left;
	}

	private Expr? ParseAnd()
	{
		Expr? left = ParseComparison();

		while (left is not null && IsWord("and"))
		{
			_index++;
			Expr? right = ParseComparison();
			left = right is null ? null : Expr.And(left, right);
		}

		return left;
	}

	private Expr? ParseComparison()
	{
		Operand? left = ParsePrimary();

		if (left is null)
		{
			return null;
		}

		if (IsMembership())
		{
			return ParseMembership(left);
		}

		if (Current.Kind != TokenKind.Compare)
		{
			return ToCondition(left);
		}

		Token op = Current;
		_index++;
		Operand? right = ParsePrimary();

		return right is null ? null : BuildComparison(left, op, right);
	}

	private Operand? ParsePrimary()
	{
		Token token = Current;

		if (token.Kind != TokenKind.End)
		{
			_index++;
		}

		return token.Kind switch
		{
			TokenKind.Open => ParseGroup(token),
			TokenKind.Number => Operand.OfNumber(token.Number, token.Start),
			TokenKind.Text => Operand.OfText(token.Text, token.Start),
			TokenKind.Word => ParseWord(token),
			TokenKind.Bad => FailBad(token),
			_ => FailExpected(token),
		};
	}

	private Operand? ParseGroup(Token open)
	{
		if (++_depth > MAX_DEPTH)
		{
			return FailNull<Operand>(
				ConditionIssue.TooDeep,
				$"conditions are nested more than {MAX_DEPTH} levels deep",
				open.Start
			);
		}

		Expr? inner = ParseOr();
		_depth--;

		if (inner is null)
		{
			return null;
		}

		if (Current.Kind != TokenKind.Close)
		{
			return FailNull<Operand>(
				ConditionIssue.Syntax,
				"missing ) to close the bracket in the condition",
				open.Start
			);
		}

		_index++;

		return Operand.OfCondition(inner, open.Start);
	}

	private Operand? ParseWord(Token word)
	{
		if (word.Text is "true" or "false")
		{
			return Operand.OfCondition(Expr.Constant(word.Text == "true"), word.Start);
		}

		if (word.Text == "not")
		{
			return ParseNot(word);
		}

		if (ConditionSyntax.IsKeyword(word.Text))
		{
			return FailNull<Operand>(
				ConditionIssue.Syntax,
				$"\"{word.Text}\" is not allowed here; a condition was expected",
				word.Start
			);
		}

		if (_schema.TryGetSlot(word.Text, out ConditionSlot? slot))
		{
			return Operand.OfSlot(slot, word.Start);
		}

		if (Current.Kind == TokenKind.Open && Current.Start == word.End)
		{
			return ParseCall(word);
		}

		ReportUnknownSlot(word);

		return Operand.OfUnknown(word.Start);
	}

	private void ReportUnknownSlot(Token word)
	{
		string? close = Suggest.Closest(word.Text, _schema.SlotList.Select(item => item.Name));
		ReportUnknown(
			ConditionIssue.UnknownSlot,
			close is null
				? $"unknown slot {_diagnostics.SlotName(word.Text)}"
				: $"unknown slot {_diagnostics.SlotName(word.Text)}. Did you mean {_diagnostics.SlotName(close)}?",
			word.Start
		);
	}

	private bool IsMembership() =>
		IsWord("in")
		|| (
			IsWord("not")
			&& _index + 1 < _tokens.Count
			&& _tokens[_index + 1] is { Kind: TokenKind.Word, Text: "in" }
		);

	private Expr? ParseMembership(Operand left)
	{
		bool negate = IsWord("not");
		_index += negate ? 2 : 1;

		if (left.Kind == OperandKind.Unknown)
		{
			return ParseList() is null ? null : Placeholder();
		}

		if (left.Slot is not ConditionSlot slot)
		{
			return FailNull<Expr>(
				ConditionIssue.TypeMismatch,
				"in needs a slot on its left, as in mood in [angry, sad]",
				left.Start
			);
		}

		List<Operand>? items = ParseList();
		Expr? member = items is null ? null : BuildMembership(slot, items, left.Start);

		return member is null || !negate ? member : Expr.Not(member);
	}

	private List<Operand>? ParseList()
	{
		Token open = Current;

		if (open.Kind is not (TokenKind.OpenList or TokenKind.Open))
		{
			return FailNull<List<Operand>>(
				ConditionIssue.Syntax,
				"in needs a list of values in [ ] or ( ), as in mood in [angry, sad]",
				open.Start
			);
		}

		TokenKind close = open.Kind == TokenKind.OpenList ? TokenKind.CloseList : TokenKind.Close;
		_index++;
		List<Operand> items = [];

		while (true)
		{
			Token item = Current;
			Operand? operand = ReadListItem(item);

			if (operand is null)
			{
				return null;
			}

			items.Add(operand);
			_index++;

			if (Current.Kind == TokenKind.Comma)
			{
				_index++;

				continue;
			}

			if (Current.Kind != close)
			{
				return FailNull<List<Operand>>(
					ConditionIssue.Syntax,
					$"the list is missing its closing {(close == TokenKind.Close ? ")" : "]")}",
					open.Start
				);
			}

			_index++;

			return items;
		}
	}

	private Operand? ReadListItem(Token item) =>
		item.Kind switch
		{
			TokenKind.Number => Operand.OfNumber(item.Number, item.Start),
			TokenKind.Text or TokenKind.Word => Operand.OfText(item.Text, item.Start),
			TokenKind.Bad => FailBad(item),
			_ => FailNull<Operand>(
				ConditionIssue.Syntax,
				item.Kind == TokenKind.End
					? "the list of values is incomplete"
					: $"unexpected \"{item.Text}\" in the list of values",
				item.Start
			),
		};

	private Expr? BuildMembership(ConditionSlot slot, List<Operand> items, int start)
	{
		if (slot.Kind == ConditionKind.Number)
		{
			return items.All(item => item.Kind == OperandKind.Number)
				? Expr.NumberIn(slot.Id, [.. items.Select(item => item.Number)])
				: FailNull<Expr>(
					ConditionIssue.TypeMismatch,
					$"{slot.Name} is a number; list numbers after in",
					start
				);
		}

		if (slot.Kind is not (ConditionKind.Text or ConditionKind.OneOf))
		{
			return FailNull<Expr>(
				ConditionIssue.TypeMismatch,
				$"{slot.Name} is {slot.Describe()}; in works on number, text and one-of slots",
				start
			);
		}

		if (items.Any(item => item.Kind == OperandKind.Number))
		{
			return FailNull<Expr>(
				ConditionIssue.TypeMismatch,
				$"{slot.Name} is {slot.Describe()}; list words or quoted values after in",
				start
			);
		}

		string? unknown =
			slot.Kind == ConditionKind.OneOf
				? items
					.Select(item => item.Text)
					.FirstOrDefault(value => Array.IndexOf(slot.Values, value) < 0)
				: null;

		if (unknown is not null)
		{
			ReportUnknown(ConditionIssue.UnknownValue, UnknownMemberMessage(slot, unknown), start);

			return Placeholder();
		}

		return Expr.TextIn(slot.Id, [.. items.Select(item => item.Text)]);
	}

	private static string UnknownMemberMessage(ConditionSlot slot, string value)
	{
		string? close = Suggest.Closest(value, slot.Values);
		string message =
			$"{slot.Name} in [...] has \"{value}\", but {slot.Name} is one of: {string.Join(", ", slot.Values)}";

		return close is null ? message : $"{message}. Did you mean \"{close}\"?";
	}

	private Operand? ParseCall(Token word)
	{
		if (!_schema.TryGetFunction(word.Text, out ConditionFunctionInfo? function))
		{
			string? close = Suggest.Closest(word.Text, _schema.FunctionNames);
			ReportUnknown(
				ConditionIssue.UnknownFunction,
				close is null
					? $"unknown function {word.Text}"
					: $"unknown function {word.Text}. Did you mean {close}?",
				word.Start
			);
			_index++;

			return ReadCallTokens(word) is null ? null : Operand.OfUnknown(word.Start);
		}

		_index++;
		List<Token>? tokens = ReadCallTokens(word);

		if (tokens is null)
		{
			return null;
		}

		if (tokens.Count != function.Args.Length)
		{
			return FailNull<Operand>(
				ConditionIssue.BadCall,
				$"function {function.Name} takes {function.Args.Length} argument{(function.Args.Length == 1 ? string.Empty : "s")} but got {tokens.Count}",
				word.Start
			);
		}

		CallArg[] args = new CallArg[tokens.Count];

		for (int i = 0; i < args.Length; i++)
		{
			CallArg? arg = ResolveCallArg(function, i, tokens[i]);

			if (arg is null)
			{
				return null;
			}

			args[i] = arg.Value;
		}

		return Operand.OfCondition(Expr.Call(function, args), word.Start);
	}

	private List<Token>? ReadCallTokens(Token word)
	{
		List<Token> tokens = [];

		if (Current.Kind == TokenKind.Close)
		{
			_index++;

			return tokens;
		}

		while (true)
		{
			Token item = Current;

			if (item.Kind is not (TokenKind.Word or TokenKind.Number or TokenKind.Text))
			{
				return item.Kind == TokenKind.Bad
					? FailBadList(item)
					: FailNull<List<Token>>(
						ConditionIssue.Syntax,
						item.Kind == TokenKind.End
							? $"missing ) to close the call of {word.Text}"
							: $"unexpected \"{item.Text}\" in the arguments of {word.Text}",
						item.Start
					);
			}

			tokens.Add(item);
			_index++;

			if (Current.Kind == TokenKind.Comma)
			{
				_index++;

				continue;
			}

			if (Current.Kind != TokenKind.Close)
			{
				return FailNull<List<Token>>(
					ConditionIssue.Syntax,
					$"missing ) to close the call of {word.Text}",
					word.Start
				);
			}

			_index++;

			return tokens;
		}
	}

	private List<Token>? FailBadList(Token token)
	{
		FailBad(token);

		return null;
	}

	private CallArg? ResolveCallArg(ConditionFunctionInfo function, int index, Token token)
	{
		ConditionArg declared = function.Args[index];
		string where = $"argument {index + 1} of {function.Name}";

		return declared.Kind switch
		{
			ConditionArgKind.Number when token.Kind == TokenKind.Number => new CallArg(
				declared.Kind,
				-1,
				string.Empty,
				token.Number
			),
			ConditionArgKind.OneOf when token.Kind is TokenKind.Word or TokenKind.Text =>
				ResolveOneOf(declared, token, where),
			ConditionArgKind.Text when token.Kind == TokenKind.Text => new CallArg(
				declared.Kind,
				-1,
				token.Text,
				0
			),
			_ when token.Kind == TokenKind.Word => ResolveSlotArg(declared, token, where),
			_ => FailArg($"{where} must be {declared.Describe()}", token),
		};
	}

	private CallArg? ResolveOneOf(ConditionArg declared, Token token, string where)
	{
		if (declared.Values.Contains(token.Text))
		{
			return new CallArg(declared.Kind, -1, token.Text, 0);
		}

		string? close = Suggest.Closest(token.Text, declared.Values);
		string message =
			$"{where} is \"{token.Text}\", but it must be one of: {string.Join(", ", declared.Values)}";
		ReportUnknown(
			ConditionIssue.UnknownValue,
			close is null ? message : $"{message}. Did you mean \"{close}\"?",
			token.Start
		);

		return new CallArg(declared.Kind, -1, token.Text, 0);
	}

	private CallArg? ResolveSlotArg(ConditionArg declared, Token token, string where)
	{
		if (declared.Kind == ConditionArgKind.OneOf)
		{
			return ResolveOneOf(declared, token, where);
		}

		if (!_schema.TryGetSlot(token.Text, out ConditionSlot? slot))
		{
			ReportUnknownSlot(token);

			return new CallArg(declared.Kind, -1, string.Empty, 0);
		}

		bool fits = declared.Kind switch
		{
			ConditionArgKind.Flag => slot.Kind == ConditionKind.Flag,
			ConditionArgKind.Number => slot.Kind == ConditionKind.Number,
			_ => slot.Kind is ConditionKind.Text or ConditionKind.OneOf,
		};

		return fits
			? new CallArg(declared.Kind, slot.Id, string.Empty, 0)
			: FailArg(
				$"{where} must be {declared.Describe()}, but {slot.Name} is {slot.Describe()}",
				token
			);
	}

	private CallArg? FailArg(string message, Token token)
	{
		Fail(ConditionIssue.BadCall, message, token.Start);

		return null;
	}

	private Operand? ParseNot(Token word)
	{
		if (++_depth > MAX_DEPTH)
		{
			return FailNull<Operand>(
				ConditionIssue.TooDeep,
				$"conditions are nested more than {MAX_DEPTH} levels deep",
				word.Start
			);
		}

		Operand? operand = ParsePrimary();
		_depth--;
		Expr? inner = operand is null ? null : ToCondition(operand);

		return inner is null ? null : Operand.OfCondition(Expr.Not(inner), word.Start);
	}

	private Expr? ToCondition(Operand operand)
	{
		if (operand.Kind == OperandKind.Condition)
		{
			return operand.Condition;
		}

		if (operand.Kind == OperandKind.Unknown)
		{
			return Placeholder();
		}

		if (operand.Slot is ConditionSlot slot)
		{
			return slot.Kind == ConditionKind.Flag
				? Expr.Flag(slot.Id)
				: FailNull<Expr>(ConditionIssue.TypeMismatch, NotACondition(slot), operand.Start);
		}

		return FailNull<Expr>(
			ConditionIssue.TypeMismatch,
			"a number or quoted text cannot be a condition on its own",
			operand.Start
		);
	}

	private static string NotACondition(ConditionSlot slot) =>
		slot.Kind switch
		{
			ConditionKind.Number => $"{slot.Name} is a number; compare it with a number",
			ConditionKind.OneOf => $"{slot.Name} is {slot.Describe()}; compare it with == or !=",
			ConditionKind.Other => PersonCondition(slot),
			_ => $"{slot.Name} is text; compare it with == or !=",
		};

	private static string PersonCondition(ConditionSlot slot) =>
		$"{slot.Name} is {slot.Describe()} and cannot be used in a condition; use a flag or a one-of slot for that";

	private Expr? BuildComparison(Operand left, Token opToken, Operand right)
	{
		CompareOp op = ReadOp(opToken.Text);

		if (left.Kind == OperandKind.Unknown || right.Kind == OperandKind.Unknown)
		{
			return Placeholder();
		}

		if (left.Kind == OperandKind.Condition || right.Kind == OperandKind.Condition)
		{
			return FailNull<Expr>(
				ConditionIssue.Syntax,
				"a condition cannot be compared; put brackets around it, as in not (x == \"a\")",
				left.Start
			);
		}

		if (left.Slot is null && right.Slot is null)
		{
			return FailNull<Expr>(
				ConditionIssue.TypeMismatch,
				"compare a slot with a value; two fixed values are always the same",
				left.Start
			);
		}

		return left.Slot is null
			? BuildSlotComparison(right, ConditionLogic.Flip(op), left)
			: BuildSlotComparison(left, op, right);
	}

	private static CompareOp ReadOp(string symbol) =>
		symbol switch
		{
			"==" => CompareOp.Equal,
			"!=" => CompareOp.NotEqual,
			"<" => CompareOp.Less,
			"<=" => CompareOp.LessOrEqual,
			">" => CompareOp.Greater,
			_ => CompareOp.GreaterOrEqual,
		};

	private Expr? BuildSlotComparison(Operand left, CompareOp op, Operand right)
	{
		ConditionSlot slot = left.Slot
			?? throw new InvalidOperationException("The left side is a slot.");

		return slot.Kind switch
		{
			ConditionKind.Number => BuildNumber(slot, op, right, left.Start),
			ConditionKind.OneOf => BuildOneOf(slot, op, right, left.Start),
			ConditionKind.Text => BuildText(slot, op, right, left.Start),
			ConditionKind.Other => FailNull<Expr>(
				ConditionIssue.TypeMismatch,
				PersonCondition(slot),
				left.Start
			),
			_ => FailNull<Expr>(
				ConditionIssue.TypeMismatch,
				$"{slot.Name} is a flag; use it on its own: {{if {slot.Name}}} or {{if not {slot.Name}}}",
				left.Start
			),
		};
	}

	private Expr? BuildNumber(ConditionSlot slot, CompareOp op, Operand right, int start)
	{
		if (right.Kind == OperandKind.Number)
		{
			ConditionLogic.CheckNumber(slot, op, right.Number, _diagnostics, start);

			return Expr.NumberToLiteral(slot.Id, op, right.Number);
		}

		return right.Slot is { Kind: ConditionKind.Number } other
			? Expr.NumberToSlot(slot.Id, op, other.Id)
			: FailNull<Expr>(
				ConditionIssue.TypeMismatch,
				$"{slot.Name} is a number; compare it with a number",
				start
			);
	}

	private Expr? BuildOneOf(ConditionSlot slot, CompareOp op, Operand right, int start)
	{
		if (op is not (CompareOp.Equal or CompareOp.NotEqual))
		{
			return FailNull<Expr>(
				ConditionIssue.TypeMismatch,
				$"{slot.Name} is {slot.Describe()}; compare it with == or !=",
				start
			);
		}

		if (right.Kind == OperandKind.Text)
		{
			if (Array.IndexOf(slot.Values, right.Text) < 0)
			{
				ReportUnknown(
					ConditionIssue.UnknownValue,
					UnknownValueMessage(slot, op, right.Text),
					start
				);

				return Placeholder();
			}

			return Expr.TextToLiteral(slot.Id, op, right.Text);
		}

		return right.Slot is { Kind: ConditionKind.OneOf or ConditionKind.Text } other
			? Expr.TextToSlot(slot.Id, op, other.Id)
			: FailNull<Expr>(
				ConditionIssue.TypeMismatch,
				$"{slot.Name} is {slot.Describe()}; compare it with a quoted value",
				start
			);
	}

	private static string UnknownValueMessage(ConditionSlot slot, CompareOp op, string value)
	{
		string? close = Suggest.Closest(value, slot.Values);
		string message =
			$"{slot.Name} {ConditionLogic.Symbol(op)} \"{value}\", but {slot.Name} is one of: {string.Join(", ", slot.Values)}";

		return close is null ? message : $"{message}. Did you mean \"{close}\"?";
	}

	private Expr? BuildText(ConditionSlot slot, CompareOp op, Operand right, int start)
	{
		if (op is not (CompareOp.Equal or CompareOp.NotEqual))
		{
			return FailNull<Expr>(
				ConditionIssue.TypeMismatch,
				$"{slot.Name} is text; compare it with == or !=",
				start
			);
		}

		if (right.Kind == OperandKind.Text)
		{
			return Expr.TextToLiteral(slot.Id, op, right.Text);
		}

		return right.Slot is { Kind: ConditionKind.OneOf or ConditionKind.Text } other
			? Expr.TextToSlot(slot.Id, op, other.Id)
			: FailNull<Expr>(
				ConditionIssue.TypeMismatch,
				$"{slot.Name} is text; compare it with quoted text or another text slot",
				start
			);
	}

	private bool IsWord(string word) => Current.Kind == TokenKind.Word && Current.Text == word;

	private Operand? FailBad(Token token)
	{
		string message = token.Text switch
		{
			['"', ..] => "the quoted text is missing its closing quote",
			"=" => "use == to compare; a single = is not allowed",
			"!" => "use != to compare, or write not before a condition",
			_ => $"unexpected \"{token.Text}\" in the condition",
		};

		return FailNull<Operand>(ConditionIssue.Syntax, message, token.Start);
	}

	private Operand? FailExpected(Token token) =>
		FailNull<Operand>(
			ConditionIssue.Syntax,
			token.Kind == TokenKind.End
				? "the condition is incomplete; a value or slot was expected"
				: $"unexpected \"{token.Text}\" where a condition was expected",
			token.Start
		);

	private T? FailNull<T>(ConditionIssue code, string message, int index)
		where T : class
	{
		Fail(code, message, index);

		return null;
	}

	private static Expr Placeholder() => Expr.Constant(true);

	private void ReportUnknown(ConditionIssue code, string message, int index)
	{
		if (!_failed)
		{
			_unknownName = true;
			_diagnostics.Error(code, message, index);
		}
	}

	private void Fail(ConditionIssue code, string message, int index)
	{
		if (!_failed)
		{
			_failed = true;
			_diagnostics.Error(code, message, index);
		}
	}
}
