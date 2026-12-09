using Auxil.Language;

namespace Auxil.Templates;

internal sealed class CheckDimension
{
	private readonly SlotKind _kind;
	private readonly string[] _texts;
	private readonly double[] _numbers;
	private readonly PersonSample[] _people;
	private readonly (string Label, Noun? Noun)[] _nouns;

	private CheckDimension(
		DimKey key,
		string label,
		SlotKind kind,
		string[] texts,
		double[] numbers,
		PersonSample[] people,
		(string Label, Noun? Noun)[] nouns
	)
	{
		Key = key;
		Label = label;
		_kind = kind;
		_texts = texts;
		_numbers = numbers;
		_people = people;
		_nouns = nouns;
	}

	internal DimKey Key { get; }

	internal int Count =>
		_kind switch
		{
			SlotKind.Flag => 2,
			SlotKind.Number => _numbers.Length,
			SlotKind.Person => _people.Length,
			SlotKind.Noun => _nouns.Length,
			_ => _texts.Length,
		};

	internal bool IsText => _kind is SlotKind.Text or SlotKind.Person or SlotKind.Noun;

	internal string Label { get; }

	internal static CheckDimension Create(
		DimKey key,
		IReadOnlyList<SlotInfo> slots,
		TemplateProgram program,
		string sample,
		ILanguage language
	)
	{
		SlotInfo slot = slots[key.Slot];
		string label =
			key.Property >= 0 ? $"{slot.Name}.{PropertyName(slot, key.Property)}" : slot.Name;

		return slot.Kind switch
		{
			SlotKind.Number => new CheckDimension(
				key,
				label,
				slot.Kind,
				[],
				NumberDomain(slot, slots, program),
				[],
				[]
			),
			SlotKind.OneOf => new CheckDimension(key, label, slot.Kind, slot.Values, [], [], []),
			SlotKind.Flag => new CheckDimension(key, label, slot.Kind, [], [], [], []),
			SlotKind.Person => new CheckDimension(
				key,
				label,
				slot.Kind,
				[],
				[],
				SamplePeople(sample, language),
				[]
			),
			SlotKind.Noun => new CheckDimension(
				key,
				label,
				slot.Kind,
				[],
				[],
				[],
				SampleNouns(sample)
			),
			_ => new CheckDimension(
				key,
				label,
				SlotKind.Text,
				TextDomain(slot, key, slots, program, sample),
				[],
				[],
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
		else if (_kind == SlotKind.Noun)
		{
			values.SetNounById(Key.Slot, _nouns[index].Noun);
		}
		else if (_kind == SlotKind.Person)
		{
			values.SetPersonById(
				Key.Slot,
				_people[index].Name,
				_people[index].Set,
				_people[index].Forms
			);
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
			SlotKind.Person => $"{Label}=\"{_people[index].Name}\" ({PronounsLabel(index)})",
			SlotKind.Noun => $"{Label}=\"{_nouns[index].Noun?.Text}\" ({_nouns[index].Label})",
			_ => $"{Label}=\"{_texts[index]}\"",
		};

	private static (string Label, Noun? Noun)[] SampleNouns(string sample) =>
		[
			("not set", null),
			("with gender and plural", new Noun(sample, Gender.Masculine, sample + "s")),
			("text only", new Noun(sample)),
		];

	private static PersonSample[] SamplePeople(string sample, ILanguage language)
	{
		PersonSample none = new(string.Empty, null, null, "not set");

		if (language is English english)
		{
			EnglishPronouns pronouns = english.Pronouns;

			return
			[
				none,
				OfSet(sample, pronouns.She),
				OfSet(sample, pronouns.He),
				OfSet(sample, pronouns.They),
			];
		}

		PronounCatalog? catalog = PersonMembers.CatalogOf(language);

		return catalog is null
			? [none]
			:
			[
				none,
				OfForms(sample, catalog.She),
				OfForms(sample, catalog.He),
				OfForms(sample, catalog.They),
			];
	}

	private static PersonSample OfSet(string name, PronounSet set) =>
		new(name, set, null, set.Subject);

	private static PersonSample OfForms(string name, PronounForms forms) =>
		new(name, null, forms, forms.Subject);

	private string PronounsLabel(int index) => _people[index].Label;

	private static string PropertyName(SlotInfo slot, int property) =>
		slot.Properties[Array.IndexOf(slot.PropertyIds, property)];

	private static IEnumerable<int> Partners(SlotInfo slot, TemplateProgram program) =>
		program
			.Pairs.Where(pair => pair.First == slot.Id)
			.Select(pair => pair.Second)
			.Concat(program.Pairs.Where(pair => pair.Second == slot.Id).Select(pair => pair.First));

	private static string[] TextDomain(
		SlotInfo slot,
		DimKey key,
		IReadOnlyList<SlotInfo> slots,
		TemplateProgram program,
		string sample
	)
	{
		IEnumerable<string> literals = key.Property < 0 ? LiteralsOf(slot, program) : [];
		IEnumerable<string> fromPartners =
			key.Property < 0
				? Partners(slot, program)
					.Select(partner => slots[partner])
					.SelectMany(partner => LiteralsOf(partner, program).Concat(partner.Values))
				: [];

		return [.. new[] { sample, string.Empty }.Concat(literals).Concat(fromPartners).Distinct()];
	}

	private static string[] LiteralsOf(SlotInfo slot, TemplateProgram program) =>
		program.TextLiterals.TryGetValue(slot.Id, out string[]? found) ? found : [];

	private static double[] NumberDomain(
		SlotInfo slot,
		IReadOnlyList<SlotInfo> slots,
		TemplateProgram program
	)
	{
		List<double> candidates = [.. Seeds(slot, program)];
		candidates.AddRange(Neighbours(Literals(slot, program)));
		List<int> partners = [.. Partners(slot, program)];

		foreach (int partner in partners)
		{
			double[] seeds = [.. Seeds(slots[partner], program)];
			candidates.AddRange(seeds);
			candidates.AddRange(Neighbours(seeds));
		}

		double[] domain =
		[
			.. candidates.Where(value => !(value < slot.Min) && !(value > slot.Max)).Distinct(),
		];

		return domain.Length > 0 ? domain : Fallback(slot, partners.Count > 0);
	}

	private static double[] Fallback(SlotInfo slot, bool paired) =>
		paired ? [0, 1] : [slot.Min ?? slot.Max ?? 0];

	private static IEnumerable<double> Seeds(SlotInfo slot, TemplateProgram program) =>
		new[] { slot.Min, slot.Max }.OfType<double>().Concat(Literals(slot, program));

	private static double[] Literals(SlotInfo slot, TemplateProgram program) =>
		program.NumberLiterals.TryGetValue(slot.Id, out double[]? found) ? found : [];

	private static IEnumerable<double> Neighbours(IEnumerable<double> values) =>
		values.SelectMany(value =>
			new[] { Math.Round(value - 0.001, 6), Math.Round(value + 0.001, 6) }
		);
}
