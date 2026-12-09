using System.Globalization;
using Auxil.Common.Text;
using Auxil.Language;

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

		bool first = index == 0;
		int property =
			first && reference.Slot.Kind == SlotKind.Text ? reference.Slot.FindProperty(name) : -1;

		if (property >= 0)
		{
			AddProperty(reference, property, name, hasArgs, start);
		}
		else if (
			first
			&& reference.Slot.Kind == SlotKind.Person
			&& PersonMembers.TryFind(name, out PersonMember member)
		)
		{
			AddMember(reference, member, name, hasArgs, start);
		}
		else
		{
			AddTransform(reference, name, args, start, first);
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

	private void AddMember(
		SlotRef reference,
		PersonMember member,
		string name,
		bool hasArgs,
		int start
	)
	{
		if (hasArgs)
		{
			Fail("T007", $"{name} is a property and takes no arguments", start);

			return;
		}

		PersonAvailability availability = PersonMembers.Check(member, _schema.Language);

		if (availability == PersonAvailability.WrongLanguage)
		{
			Fail(
				"T041",
				WrongLanguageMessage(reference, name, PersonMembers.LanguagesOf(member), true),
				start
			);
		}
		else if (availability == PersonAvailability.NoFixedForm)
		{
			Fail(
				"T042",
				$"\"{name}\" has no single fixed form in {_schema.Language.Name} ({_schema.Language.Code}), because it depends on the possessed noun. {ValidHere(reference, true)}",
				start
			);
		}
		else
		{
			reference.Member = member;
		}
	}

	private void AddTransform(
		SlotRef reference,
		string name,
		List<(int Start, int End)> args,
		int start,
		bool first
	)
	{
		if (_schema.TryGetTransform(name, out TransformInfo? declared))
		{
			AddCall(reference, declared, args, declared.ArgCount, start);
		}
		else if (TemplateGrammar.TryFind(name, out GrammarMember? grammar))
		{
			AddGrammar(reference, grammar, args, start, first);
		}
		else if (PersonMembers.TryFind(name, out _))
		{
			Fail("T040", WrongKindMessage(reference, name, [SlotKind.Person], first), start);
		}
		else
		{
			Fail("T006", UnknownMemberMessage(reference, name, first), start);
		}
	}

	private void AddCall(
		SlotRef reference,
		TransformInfo transform,
		List<(int Start, int End)> args,
		int minArgs,
		int start
	)
	{
		if (!ArityFits(transform.Name, minArgs, transform.ArgCount, args.Count, start))
		{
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

	private void AddGrammar(
		SlotRef reference,
		GrammarMember grammar,
		List<(int Start, int End)> args,
		int start,
		bool first
	)
	{
		SlotKind kind = first ? reference.Slot.Kind : SlotKind.Text;

		if (!grammar.Kinds.Contains(kind))
		{
			Fail("T040", WrongKindMessage(reference, grammar.Name, grammar.Kinds, first), start);

			return;
		}

		if (!grammar.Supports(_schema.Language, kind))
		{
			Fail(
				"T041",
				WrongLanguageMessage(reference, grammar.Name, grammar.LanguagesFor(kind), first),
				start
			);

			return;
		}

		if (!ArityFits(grammar.Name, grammar.MinArgs, grammar.Args.Length, args.Count, start))
		{
			return;
		}

		TransformInfo bound = grammar.Bind(_schema.Language, kind, args.Count);
		AddCall(reference, bound, args, args.Count, start);

		if (!_failed)
		{
			CheckGrammarArguments(grammar, reference.Calls[^1].Args, args);
		}
	}

	private bool ArityFits(string name, int min, int max, int given, int start)
	{
		if (given >= min && given <= max)
		{
			return true;
		}

		string expected = min == max ? Plural(min) : $"{min} or {max} arguments";
		Fail("T008", $"transform {name} takes {expected} but got {given}", start);

		return false;
	}

	private static string Plural(int count) =>
		$"{count} argument{(count == 1 ? string.Empty : "s")}";

	private void CheckGrammarArguments(
		GrammarMember grammar,
		TransformArg[] resolved,
		List<(int Start, int End)> ranges
	)
	{
		for (int i = 0; i < resolved.Length && !_failed; i++)
		{
			string raw = _text[ranges[i].Start..ranges[i].End].Trim();
			string? problem =
				grammar.Args[i] == GrammarArg.Count ? CountProblem(resolved[i], raw)
				: grammar.Args[i] == GrammarArg.Noun ? NounProblem(resolved[i], raw)
				: WordProblem(resolved[i], raw);

			if (problem is not null)
			{
				Fail("T009", $"{grammar.Name}: {problem}", ranges[i].Start);
			}
		}
	}

	private string? CountProblem(TransformArg arg, string raw)
	{
		if (arg.Slot >= 0)
		{
			SlotInfo slot = _schema.SlotList[arg.Slot];

			return slot.Kind == SlotKind.Number
				? null
				: $"the count must be a number slot or a whole number, but {slot.Name} is {slot.Describe()}";
		}

		return raw[0] != '"' && GrammarForms.TryWhole(arg.Literal, out _)
			? null
			: $"the count must be a number slot or a whole number, not {raw}";
	}

	private string? NounProblem(TransformArg arg, string raw)
	{
		bool english = _schema.Language is English;

		if (arg.Slot >= 0)
		{
			SlotInfo slot = _schema.SlotList[arg.Slot];
			bool fits =
				slot.Kind == SlotKind.Noun
				|| (english && slot.Kind is SlotKind.Text or SlotKind.OneOf);

			return fits
				? null
				: $"the noun must be a noun slot{(english ? ", a text slot or a quoted word" : $" in {_schema.Language.Name}")}, but {slot.Name} is {slot.Describe()}";
		}

		return english && raw[0] == '"' && !GrammarForms.Blank(arg.Literal)
			? null
			: $"the noun must be a noun slot{(english ? ", a text slot or a quoted word" : $" in {_schema.Language.Name}")}, not {raw}";
	}

	private string? WordProblem(TransformArg arg, string raw)
	{
		if (arg.Slot >= 0)
		{
			SlotInfo slot = _schema.SlotList[arg.Slot];

			return slot.Kind is SlotKind.Number
				? $"the word must be a quoted word such as \"look\" or a text slot, but {slot.Name} is {slot.Describe()}"
				: null;
		}

		return raw[0] == '"' && !GrammarForms.Blank(arg.Literal)
			? null
			: $"the word must be a quoted word such as \"look\" or a text slot, not {raw}";
	}

	private string WrongKindMessage(
		SlotRef reference,
		string name,
		IEnumerable<SlotKind> kinds,
		bool first
	)
	{
		string works = TemplateMembers.KindList(kinds);
		string where = first
			? $"{{{reference.Slot.Name}}} is a {TemplateMembers.KindName(reference.Slot.Kind)} slot"
			: "after a property or transform the value is text";

		return $"{where}, but \"{name}\" only works on {works}. {ValidHere(reference, first)}";
	}

	private string WrongLanguageMessage(
		SlotRef reference,
		string name,
		string[]? languages,
		bool first
	) =>
		$"\"{name}\" is {(languages is null ? "not available" : OnlyPhrase(languages))}, but this template's language is {_schema.Language.Name} ({_schema.Language.Code}). {ValidHere(reference, first)}";

	private static string OnlyPhrase(string[] codes)
	{
		string[] names = [.. codes.Select(code => Languages.Get(code).Name)];

		return names.Length == 1
			? $"{names[0]}-only"
			: $"only available in {TemplateMembers.JoinOr(names)}";
	}

	private string ValidHere(SlotRef reference, bool first) =>
		$"Valid here: {string.Join(", ", TemplateMembers.Valid(_schema, reference.Slot, first))}";

	private string UnknownMemberMessage(SlotRef reference, string name, bool first)
	{
		string baseMessage = $"{{{reference.Slot.Name}}} has no property or transform \"{name}\"";
		string? close = Suggest.Closest(
			name,
			TemplateMembers
				.Valid(_schema, reference.Slot, first)
				.Select(TemplateMembers.NameOf)
				.Distinct()
		);

		if (close is not null)
		{
			return $"{baseMessage}. Did you mean \"{close}\"?";
		}

		string? elsewhere = Suggest.Closest(name, TemplateMembers.Known(_schema, reference.Slot));

		if (elsewhere is null)
		{
			return baseMessage;
		}

		return $"{baseMessage}. Did you mean \"{elsewhere}\"? {UnavailableReason(reference, elsewhere, first)} {ValidHere(reference, first)}";
	}

	private string UnavailableReason(SlotRef reference, string member, bool first)
	{
		SlotKind kind = first ? reference.Slot.Kind : SlotKind.Text;
		string[]? only = null;

		if (
			TemplateGrammar.TryFind(member, out GrammarMember? grammar)
			&& grammar.Kinds.Contains(kind)
			&& !grammar.Supports(_schema.Language, kind)
		)
		{
			only = grammar.LanguagesFor(kind);
		}
		else if (kind == SlotKind.Person && PersonMembers.TryFind(member, out PersonMember person))
		{
			only = PersonMembers.LanguagesOf(person);
		}

		return only is null
			? $"It does not work here: {{{reference.Slot.Name}}} is a {TemplateMembers.KindName(reference.Slot.Kind)} slot."
			: $"It is {OnlyPhrase(only)}, but this template's language is {_schema.Language.Name} ({_schema.Language.Code}).";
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
