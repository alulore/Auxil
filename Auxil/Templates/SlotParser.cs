using System.Globalization;

namespace Auxil.Templates;

internal sealed class SlotParser
{
	private readonly string _text;
	private readonly int _end;
	private readonly TemplateSchema _schema;
	private readonly Diagnostics _diagnostics;
	private int _pos;
	private bool _failed;

	private SlotParser(
		string text,
		int start,
		int end,
		TemplateSchema schema,
		Diagnostics diagnostics
	)
	{
		_text = text;
		_pos = start;
		_end = end;
		_schema = schema;
		_diagnostics = diagnostics;

		while (_pos < _end && char.IsWhiteSpace(_text[_pos]))
		{
			_pos++;
		}

		while (_end > _pos && char.IsWhiteSpace(_text[_end - 1]))
		{
			_end--;
		}
	}

	internal static SlotRef? Parse(
		string text,
		int start,
		int end,
		TemplateSchema schema,
		Diagnostics diagnostics
	) => new SlotParser(text, start, end, schema, diagnostics).ParseSlot();

	private SlotRef? ParseSlot()
	{
		int start = _pos;
		SlotInfo? slot = ReadSlotName();

		if (slot is null)
		{
			return null;
		}

		SlotRef reference = new(slot);
		int segment = 0;

		while (_pos < _end && !_failed)
		{
			ParseSegment(reference, segment++);
		}

		if (!_failed && slot.Kind == SlotKind.Flag)
		{
			Fail(
				"T010",
				$"{slot.Name} is a flag and has no text to show. Use it in a condition: {{if {slot.Name}}}...{{end}}",
				start
			);
		}

		return _failed ? null : reference;
	}

	private SlotInfo? ReadSlotName()
	{
		int start = _pos;
		string name = ReadIdentifier();

		if (name.Length == 0)
		{
			Fail(
				"T007",
				_pos >= _end
					? "empty slot {}. Write a slot name, for example {name}"
					: $"a slot must start with a name, but found '{_text[_pos]}'",
				start
			);

			return null;
		}

		if (TemplateSyntax.IsKeyword(name))
		{
			Fail("T022", $"{name} is a reserved word and cannot be a slot name", start);

			return null;
		}

		if (_schema.TryGetSlot(name, out SlotInfo? slot))
		{
			return slot;
		}

		Fail("T005", UnknownSlotMessage(name), start);

		return null;
	}

	private string UnknownSlotMessage(string name)
	{
		string? close = Suggest.Closest(name, _schema.SlotList.Select(item => item.Name));

		return close is null
			? $"unknown slot {{{name}}}"
			: $"unknown slot {{{name}}}. Did you mean {{{close}}}?";
	}

	private void ParseSegment(SlotRef reference, int index)
	{
		int start = _pos;

		if (_text[_pos] != '.')
		{
			Fail(
				"T007",
				$"unexpected '{_text[_pos]}' after {{{reference.Slot.Name}}}; use . to add a property or transform",
				start
			);

			return;
		}

		_pos++;
		string name = ReadIdentifier();

		if (name.Length == 0)
		{
			Fail("T007", "expected a property or transform name after '.'", start);

			return;
		}

		bool hasArgs = _pos < _end && _text[_pos] == '(';
		List<(int Start, int End)> args = hasArgs ? ReadArguments() : [];

		if (_failed)
		{
			return;
		}

		int property =
			index == 0 && reference.Slot.Kind == SlotKind.Text
				? reference.Slot.FindProperty(name)
				: -1;

		if (property >= 0)
		{
			AddProperty(reference, property, name, hasArgs, start);
		}
		else
		{
			AddTransform(reference, name, args, start);
		}
	}

	private void AddProperty(SlotRef reference, int property, string name, bool hasArgs, int start)
	{
		if (hasArgs)
		{
			Fail("T007", $"{name} is a property and takes no arguments", start);

			return;
		}

		reference.Property = property;
	}

	private void AddTransform(
		SlotRef reference,
		string name,
		List<(int Start, int End)> args,
		int start
	)
	{
		if (!_schema.TryGetTransform(name, out TransformInfo? transform))
		{
			Fail("T006", UnknownMemberMessage(reference, name), start);

			return;
		}

		if (transform.ArgCount != args.Count)
		{
			Fail(
				"T008",
				$"transform {name} takes {transform.ArgCount} argument{(transform.ArgCount == 1 ? string.Empty : "s")} but got {args.Count}",
				start
			);

			return;
		}

		TransformArg[] resolved =
		[
			.. args.Select(range => ResolveArgument(range.Start, range.End)),
		];

		if (!_failed)
		{
			reference.Calls.Add(new TransformCall(transform, resolved));
		}
	}

	private string UnknownMemberMessage(SlotRef reference, string name)
	{
		IEnumerable<string> properties =
			reference.Calls.Count == 0 && reference.Property < 0 ? reference.Slot.Properties : [];
		string? close = Suggest.Closest(
			name,
			properties.Concat(_schema.TransformList.Select(item => item.Name))
		);
		string baseMessage = $"{{{reference.Slot.Name}}} has no property or transform \"{name}\"";

		return close is null ? baseMessage : $"{baseMessage}. Did you mean \"{close}\"?";
	}

	private TransformArg ResolveArgument(int start, int end)
	{
		string text = _text[start..end].Trim();

		if (text.Length == 0)
		{
			return FailArgument("empty argument", start);
		}

		if (text[0] == '"')
		{
			return ResolveQuoted(text, start);
		}

		return char.IsDigit(text[0]) || text[0] == '-'
			? ResolveNumber(text, start)
			: ResolveSlotArgument(text, start);
	}

	private TransformArg FailArgument(string message, int start)
	{
		Fail("T009", message, start);

		return new TransformArg(-1, string.Empty);
	}

	private TransformArg ResolveQuoted(string text, int start)
	{
		if (text.Length < 2 || text[^1] != '"')
		{
			Fail("T009", $"the argument {text} is missing its closing quote", start);

			return new TransformArg(-1, string.Empty);
		}

		return new TransformArg(-1, text[1..^1]);
	}

	private TransformArg ResolveNumber(string text, int start)
	{
		if (
			!double.TryParse(
				text,
				NumberStyles.Float,
				CultureInfo.InvariantCulture,
				out double number
			) || !double.IsFinite(number)
		)
		{
			Fail(
				"T009",
				$"the argument {text} is not a number. Write a number, a slot name or \"text\"",
				start
			);
		}

		return new TransformArg(-1, text);
	}

	private TransformArg ResolveSlotArgument(string text, int start)
	{
		if (!TemplateSyntax.IsIdentifier(text))
		{
			return FailArgument(
				$"the argument {text} must be a slot name, a number or \"quoted text\"",
				start
			);
		}

		if (TemplateSyntax.IsKeyword(text))
		{
			Fail("T022", $"{text} is a reserved word and cannot be a slot name", start);

			return new TransformArg(-1, string.Empty);
		}

		if (!_schema.TryGetSlot(text, out SlotInfo? slot))
		{
			_failed = true;
			_diagnostics.Error("T005", UnknownSlotMessage(text), start);

			return new TransformArg(-1, string.Empty);
		}

		return slot.Kind == SlotKind.Flag
			? FailArgument($"{text} is a flag and cannot be a transform argument", start)
			: new TransformArg(slot.Id, string.Empty);
	}

	private List<(int Start, int End)> ReadArguments()
	{
		int open = _pos;
		int close = FindClose(open);

		if (close < 0)
		{
			Fail("T007", "missing ) to close the transform arguments", open);

			return [];
		}

		_pos = close + 1;

		return SplitArguments(open + 1, close);
	}

	private int FindClose(int open)
	{
		bool quoted = false;

		for (int i = open + 1; i < _end; i++)
		{
			if (_text[i] == '"')
			{
				quoted = !quoted;
			}
			else if (_text[i] == ')' && !quoted)
			{
				return i;
			}
		}

		return -1;
	}

	private List<(int Start, int End)> SplitArguments(int start, int end)
	{
		List<(int Start, int End)> ranges = [];

		if (_text.AsSpan(start, end - start).Trim().IsEmpty)
		{
			return ranges;
		}

		bool quoted = false;
		int from = start;

		for (int i = start; i < end; i++)
		{
			if (_text[i] == '"')
			{
				quoted = !quoted;
			}
			else if (_text[i] == ',' && !quoted)
			{
				ranges.Add((from, i));
				from = i + 1;
			}
		}

		ranges.Add((from, end));

		return ranges;
	}

	private string ReadIdentifier()
	{
		int start = _pos;

		while (_pos < _end && TemplateSyntax.IsIdentifierPart(_text[_pos]))
		{
			_pos++;
		}

		return start < _pos && TemplateSyntax.IsIdentifierStart(_text[start])
			? _text[start.._pos]
			: ResetEmpty(start);
	}

	private string ResetEmpty(int start)
	{
		_pos = start;

		return string.Empty;
	}

	private void Fail(string code, string message, int index)
	{
		_failed = true;
		_diagnostics.Error(code, message, index);
	}
}
