using Auxil.Common.Text;
using Auxil.Conditions;

namespace Auxil.Formulas;

/// <summary>Reads a formula from left to right. Unknown names are reported and read past; a syntax error stops it.</summary>
internal sealed class FormulaParser
{
	private const int MAX_DEPTH = 24;
	private const int MAX_PARTS = 500;

	private readonly string _text;
	private readonly FormulaSchema _schema;
	private readonly string? _source;
	private readonly List<FormulaError> _errors = [];
	private readonly List<ConditionSlot> _slots = [];
	private int _position;
	private int _depth;
	private int _parts;
	private bool _stopped;

	internal FormulaParser(string text, FormulaSchema schema, string? source)
	{
		_text = text;
		_schema = schema;
		_source = source;
	}

	internal IReadOnlyList<FormulaError> Errors => _errors;

	/// <summary>The numbers the formula reads, each once, in the order they first appear.</summary>
	internal IReadOnlyList<ConditionSlot> Slots => _slots;

	private char Current
	{
		get
		{
			while (_position < _text.Length && char.IsWhiteSpace(_text[_position]))
			{
				_position++;
			}

			return _position < _text.Length ? _text[_position] : '\0';
		}
	}

	private bool IsAtEnd => Current == '\0' && _position >= _text.Length;

	internal FormulaNode? Parse()
	{
		if (IsAtEnd)
		{
			return Stop(
				FormulaCodes.SYNTAX,
				"the formula is empty; write something like 10 + level * 2",
				0
			);
		}

		FormulaNode? formula = ParseSum();

		if (formula is not null && !IsAtEnd)
		{
			StopAtUnexpected();
		}

		return _errors.Count == 0 ? formula : null;
	}

	private FormulaNode? ParseSum() => ParseOperations(ParseProduct, '+', '-');

	private FormulaNode? ParseProduct() => ParseOperations(ParsePart, '*', '/');

	private FormulaNode? ParseOperations(Func<FormulaNode?> parseOperand, char first, char second)
	{
		FormulaNode? left = parseOperand();

		while (left is not null && (Current == first || Current == second))
		{
			char symbol = Current;
			int start = _position++;
			FormulaNode? right = parseOperand();

			if (symbol == '/' && right is FormulaNode.Number { Value: 0.0 })
			{
				Report(FormulaCodes.DIVIDES_BY_ZERO, "a number cannot be divided by 0", start);
			}

			left = right is null ? null : new FormulaNode.Operation(symbol, left, right);
		}

		return left;
	}

	private FormulaNode? ParsePart()
	{
		int start = IsAtEnd ? _text.Length : _position;

		if (++_parts > MAX_PARTS)
		{
			return Stop(
				FormulaCodes.TOO_LONG,
				$"the formula has more than {MAX_PARTS} parts; split it up",
				start
			);
		}

		if (++_depth > MAX_DEPTH)
		{
			return Stop(
				FormulaCodes.TOO_LONG,
				$"brackets are nested more than {MAX_DEPTH} levels deep",
				start
			);
		}

		FormulaNode? part = Current switch
		{
			'(' => ParseBrackets(start),
			'-' => ParseNegative(),
			>= '0' and <= '9' => ParseNumber(),
			char c when ConditionSyntax.IsIdentifierStart(c) => ParseName(),
			_ => StopAtUnexpected(),
		};
		_depth--;

		return part;
	}

	private FormulaNode? ParseBrackets(int start)
	{
		_position++;
		FormulaNode? inner = ParseSum();

		return inner is null || TakeClose(start) ? inner : null;
	}

	private FormulaNode.Negative? ParseNegative()
	{
		_position++;
		FormulaNode? operand = ParsePart();

		return operand is null ? null : new FormulaNode.Negative(operand);
	}

	private FormulaNode? ParseNumber()
	{
		Token token = ExpressionTokenizer.ReadNumber(_text, _position, _text.Length);

		if (token.Kind == TokenKind.Bad)
		{
			return Stop(FormulaCodes.SYNTAX, "the number is too large", _position);
		}

		_position = token.End;

		return new FormulaNode.Number(token.Number, token.Text);
	}

	private FormulaNode? ParseName()
	{
		Token word = ExpressionTokenizer.ReadWord(_text, _position, _text.Length);
		_position = word.End;

		if (Current == '(')
		{
			return ParseCall(word);
		}

		if (_schema.Slots.TryGetSlot(word.Text, out ConditionSlot? slot))
		{
			if (!_slots.Contains(slot))
			{
				_slots.Add(slot);
			}

			return new FormulaNode.Name(slot);
		}

		if (_schema.TryGetFunction(word.Text, out _))
		{
			return Stop(
				FormulaCodes.BAD_CALL,
				$"{word.Text} is a function; write its arguments in brackets after it",
				word.Start
			);
		}

		Report(
			FormulaCodes.UNKNOWN_NAME,
			WithSuggestion(
				$"unknown name {word.Text}",
				word.Text,
				_schema.Slots.SlotList.Select(item => item.Name)
			),
			word.Start
		);

		return Placeholder();
	}

	private FormulaNode? ParseCall(Token word)
	{
		List<FormulaNode>? arguments = ParseArguments();

		if (arguments is null)
		{
			return null;
		}

		if (!_schema.TryGetFunction(word.Text, out FormulaFunctionInfo? function))
		{
			Report(
				FormulaCodes.UNKNOWN_FUNCTION,
				WithSuggestion($"unknown function {word.Text}", word.Text, _schema.FunctionNames),
				word.Start
			);

			return Placeholder();
		}

		if (!function.Takes(arguments.Count))
		{
			Report(
				FormulaCodes.BAD_CALL,
				$"function {function.Name} takes {function.Expected()} but got {arguments.Count}",
				word.Start
			);

			return Placeholder();
		}

		return new FormulaNode.Call(function, [.. arguments]);
	}

	private List<FormulaNode>? ParseArguments()
	{
		int open = _position++;
		List<FormulaNode> arguments = [];

		if (Current == ')')
		{
			_position++;

			return arguments;
		}

		while (ParseSum() is { } argument)
		{
			arguments.Add(argument);

			if (Current != ',')
			{
				return TakeClose(open) ? arguments : null;
			}

			_position++;
		}

		return null;
	}

	private bool TakeClose(int open)
	{
		if (Current == ')')
		{
			_position++;

			return true;
		}

		if (IsAtEnd)
		{
			Stop(FormulaCodes.SYNTAX, "missing ) to close the bracket", open);
		}
		else
		{
			StopAtUnexpected();
		}

		return false;
	}

	private static string WithSuggestion(
		string message,
		string word,
		IEnumerable<string> candidates
	)
	{
		string? close = Suggest.Closest(word, candidates);

		return close is null ? message : $"{message}. Did you mean {close}?";
	}

	private static FormulaNode.Number Placeholder() => new(1.0, "1");

	private FormulaNode? StopAtUnexpected() =>
		IsAtEnd
			? Stop(
				FormulaCodes.SYNTAX,
				"the formula is incomplete; a number or name was expected",
				_text.Length
			)
			: Stop(
				FormulaCodes.SYNTAX,
				$"unexpected \"{CurrentWord()}\" in the formula",
				_position
			);

	private string CurrentWord() =>
		ConditionSyntax.IsIdentifierStart(Current)
			? ExpressionTokenizer.ReadWord(_text, _position, _text.Length).Text
			: Current.ToString();

	private FormulaNode? Stop(string code, string message, int position)
	{
		if (!_stopped)
		{
			_stopped = true;
			Report(code, message, position);
		}

		return null;
	}

	private void Report(string code, string message, int position) =>
		_errors.Add(new FormulaError(code, message, _source, position));
}
