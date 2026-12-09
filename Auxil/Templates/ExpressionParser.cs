namespace Auxil.Templates;

internal sealed class ExpressionParser
{
	private const int MAX_DEPTH = 24;

	private readonly List<Token> _tokens;
	private readonly TemplateSchema _schema;
	private readonly Diagnostics _diagnostics;
	private int _index;
	private int _depth;
	private bool _failed;

	private ExpressionParser(
		string text,
		int start,
		int end,
		TemplateSchema schema,
		Diagnostics diagnostics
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
		TemplateSchema schema,
		Diagnostics diagnostics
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
				"T019",
				$"unexpected \"{parser.Current.Text}\" in the condition",
				parser.Current.Start
			);
		}
		if (parser._failed || expr is null)
		{
			return null;
		}

		TemplateLogic.CheckCondition(expr, schema.SlotList, diagnostics, parser._tokens[0].Start);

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
				"T034",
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
				"T019",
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

		if (TemplateSyntax.IsKeyword(word.Text))
		{
			return FailNull<Operand>(
				"T019",
				$"\"{word.Text}\" is not allowed here; a condition was expected",
				word.Start
			);
		}

		if (_schema.TryGetSlot(word.Text, out SlotInfo? slot))
		{
			return Operand.OfSlot(slot, word.Start);
		}

		string? close = Suggest.Closest(word.Text, _schema.SlotList.Select(item => item.Name));

		return FailNull<Operand>(
			"T005",
			close is null
				? $"unknown slot {{{word.Text}}}"
				: $"unknown slot {{{word.Text}}}. Did you mean {{{close}}}?",
			word.Start
		);
	}

	private Operand? ParseNot(Token word)
	{
		if (++_depth > MAX_DEPTH)
		{
			return FailNull<Operand>(
				"T034",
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

		if (operand.Slot is SlotInfo slot)
		{
			return slot.Kind == SlotKind.Flag
				? Expr.Flag(slot.Id)
				: FailNull<Expr>("T020", NotACondition(slot), operand.Start);
		}

		return FailNull<Expr>(
			"T020",
			"a number or quoted text cannot be a condition on its own",
			operand.Start
		);
	}

	private static string NotACondition(SlotInfo slot) =>
		slot.Kind switch
		{
			SlotKind.Number => $"{slot.Name} is a number; compare it with a number",
			SlotKind.OneOf => $"{slot.Name} is {slot.Describe()}; compare it with == or !=",
			SlotKind.Person or SlotKind.Noun => PersonCondition(slot),
			_ => $"{slot.Name} is text; compare it with == or !=",
		};

	private static string PersonCondition(SlotInfo slot) =>
		$"{slot.Name} is {slot.Describe()} and cannot be used in a condition; use a flag or a one-of slot for that";

	private Expr? BuildComparison(Operand left, Token opToken, Operand right)
	{
		CompareOp op = ReadOp(opToken.Text);

		if (left.Kind == OperandKind.Condition || right.Kind == OperandKind.Condition)
		{
			return FailNull<Expr>(
				"T019",
				"a condition cannot be compared; put brackets around it, as in not (x == \"a\")",
				left.Start
			);
		}

		if (left.Slot is null && right.Slot is null)
		{
			return FailNull<Expr>(
				"T020",
				"compare a slot with a value; two fixed values are always the same",
				left.Start
			);
		}

		return left.Slot is null
			? BuildSlotComparison(right, TemplateLogic.Flip(op), left)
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
		SlotInfo slot = left.Slot
			?? throw new InvalidOperationException("The left side is a slot.");

		return slot.Kind switch
		{
			SlotKind.Number => BuildNumber(slot, op, right, left.Start),
			SlotKind.OneOf => BuildOneOf(slot, op, right, left.Start),
			SlotKind.Text => BuildText(slot, op, right, left.Start),
			SlotKind.Person or SlotKind.Noun => FailNull<Expr>(
				"T020",
				PersonCondition(slot),
				left.Start
			),
			_ => FailNull<Expr>(
				"T020",
				$"{slot.Name} is a flag; use it on its own: {{if {slot.Name}}} or {{if not {slot.Name}}}",
				left.Start
			),
		};
	}

	private Expr? BuildNumber(SlotInfo slot, CompareOp op, Operand right, int start)
	{
		if (right.Kind == OperandKind.Number)
		{
			TemplateLogic.CheckNumber(slot, op, right.Number, _diagnostics, start);

			return Expr.NumberToLiteral(slot.Id, op, right.Number);
		}

		return right.Slot is { Kind: SlotKind.Number } other
			? Expr.NumberToSlot(slot.Id, op, other.Id)
			: FailNull<Expr>("T020", $"{slot.Name} is a number; compare it with a number", start);
	}

	private Expr? BuildOneOf(SlotInfo slot, CompareOp op, Operand right, int start)
	{
		if (op is not (CompareOp.Equal or CompareOp.NotEqual))
		{
			return FailNull<Expr>(
				"T020",
				$"{slot.Name} is {slot.Describe()}; compare it with == or !=",
				start
			);
		}

		if (right.Kind == OperandKind.Text)
		{
			return Array.IndexOf(slot.Values, right.Text) >= 0
				? Expr.TextToLiteral(slot.Id, op, right.Text)
				: FailNull<Expr>("T021", UnknownValueMessage(slot, op, right.Text), start);
		}

		return right.Slot is { Kind: SlotKind.OneOf or SlotKind.Text } other
			? Expr.TextToSlot(slot.Id, op, other.Id)
			: FailNull<Expr>(
				"T020",
				$"{slot.Name} is {slot.Describe()}; compare it with a quoted value",
				start
			);
	}

	private static string UnknownValueMessage(SlotInfo slot, CompareOp op, string value)
	{
		string? close = Suggest.Closest(value, slot.Values);
		string message =
			$"{slot.Name} {TemplateLogic.Symbol(op)} \"{value}\", but {slot.Name} is one of: {string.Join(", ", slot.Values)}";

		return close is null ? message : $"{message}. Did you mean \"{close}\"?";
	}

	private Expr? BuildText(SlotInfo slot, CompareOp op, Operand right, int start)
	{
		if (op is not (CompareOp.Equal or CompareOp.NotEqual))
		{
			return FailNull<Expr>("T020", $"{slot.Name} is text; compare it with == or !=", start);
		}

		if (right.Kind == OperandKind.Text)
		{
			return Expr.TextToLiteral(slot.Id, op, right.Text);
		}

		return right.Slot is { Kind: SlotKind.OneOf or SlotKind.Text } other
			? Expr.TextToSlot(slot.Id, op, other.Id)
			: FailNull<Expr>(
				"T020",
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

		return FailNull<Operand>("T019", message, token.Start);
	}

	private Operand? FailExpected(Token token) =>
		FailNull<Operand>(
			"T019",
			token.Kind == TokenKind.End
				? "the condition is incomplete; a value or slot was expected"
				: $"unexpected \"{token.Text}\" where a condition was expected",
			token.Start
		);

	private T? FailNull<T>(string code, string message, int index)
		where T : class
	{
		Fail(code, message, index);

		return null;
	}

	private void Fail(string code, string message, int index)
	{
		if (!_failed)
		{
			_failed = true;
			_diagnostics.Error(code, message, index);
		}
	}
}
