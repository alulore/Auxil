namespace Auxil.Templates;

internal sealed class CheckDimension
{
	private readonly SlotKind _kind;
	private readonly string[] _texts;
	private readonly double[] _numbers;

	private CheckDimension(
		DimKey key,
		string label,
		SlotKind kind,
		string[] texts,
		double[] numbers
	)
	{
		Key = key;
		Label = label;
		_kind = kind;
		_texts = texts;
		_numbers = numbers;
	}

	internal DimKey Key { get; }

	internal int Count =>
		_kind switch
		{
			SlotKind.Flag => 2,
			SlotKind.Number => _numbers.Length,
			_ => _texts.Length,
		};

	internal bool IsText => _kind == SlotKind.Text;

	internal string Label { get; }

	internal static CheckDimension Create(
		DimKey key,
		SlotInfo slot,
		TemplateProgram program,
		string sample
	)
	{
		string label =
			key.Property >= 0 ? $"{slot.Name}.{PropertyName(slot, key.Property)}" : slot.Name;

		return slot.Kind switch
		{
			SlotKind.Number => new CheckDimension(
				key,
				label,
				slot.Kind,
				[],
				NumberDomain(slot, program)
			),
			SlotKind.OneOf => new CheckDimension(key, label, slot.Kind, slot.Values, []),
			SlotKind.Flag => new CheckDimension(key, label, slot.Kind, [], []),
			_ => new CheckDimension(
				key,
				label,
				SlotKind.Text,
				TextDomain(slot, key, program, sample),
				[]
			),
		};
	}

	internal void Apply(int index, TemplateValues values)
	{
		if (Key.Property >= 0)
		{
			values.SetPropertyById(Key.Property, _texts[index]);
		}
		else if (_kind == SlotKind.Number)
		{
			values.SetNumberById(Key.Slot, _numbers[index]);
		}
		else if (_kind == SlotKind.Flag)
		{
			values.SetFlagById(Key.Slot, index == 1);
		}
		else
		{
			values.SetTextById(Key.Slot, _texts[index]);
		}
	}

	internal string Describe(int index) =>
		_kind switch
		{
			SlotKind.Flag => $"{Label}={(index == 1 ? "true" : "false")}",
			SlotKind.Number => $"{Label}={TemplateSyntax.FormatNumber(_numbers[index])}",
			SlotKind.OneOf => $"{Label}=\"{_texts[index]}\"",
			_ => $"{Label}=\"{_texts[index]}\"",
		};

	private static string PropertyName(SlotInfo slot, int property) =>
		slot.Properties[Array.IndexOf(slot.PropertyIds, property)];

	private static string[] TextDomain(
		SlotInfo slot,
		DimKey key,
		TemplateProgram program,
		string sample
	)
	{
		IEnumerable<string> literals =
			key.Property < 0 && program.TextLiterals.TryGetValue(slot.Id, out string[]? found)
				? found
				: [];

		return [.. new[] { sample, string.Empty }.Concat(literals).Distinct()];
	}

	private static double[] NumberDomain(SlotInfo slot, TemplateProgram program)
	{
		List<double> candidates = [];

		AddIfSet(candidates, slot.Min);
		AddIfSet(candidates, slot.Max);

		if (program.NumberLiterals.TryGetValue(slot.Id, out double[]? literals))
		{
			foreach (double literal in literals)
			{
				candidates.AddRange([
					literal,
					Math.Round(literal - 0.001, 6),
					Math.Round(literal + 0.001, 6),
				]);
			}
		}

		double[] domain =
		[
			.. candidates.Where(value => !(value < slot.Min) && !(value > slot.Max)).Distinct(),
		];

		return domain.Length == 0 ? [slot.Min ?? slot.Max ?? 0] : domain;
	}

	private static void AddIfSet(List<double> candidates, double? value)
	{
		if (value is double set)
		{
			candidates.Add(set);
		}
	}
}
