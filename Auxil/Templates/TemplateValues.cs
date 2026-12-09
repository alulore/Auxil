using Auxil.Common.Text;
using Auxil.Conditions;
using Auxil.Language;

namespace Auxil.Templates;

/// <summary>
/// The values a template renders with, checked against a <see cref="TemplateSchema" /> as they are
/// set: an undeclared name, a value of the wrong type or a value out of range throws at once. Reuse
/// one instance by setting new values; it is not thread-safe.
/// </summary>
[PublicAPI]
public sealed class TemplateValues : IValueSource
{
	private readonly string?[] _texts;
	private readonly double[] _numbers;
	private readonly bool[] _flags;
	private readonly string?[] _properties;
	private readonly PronounSet?[] _people;
	private readonly PronounForms?[] _forms;
	private readonly Noun?[] _nouns;
	private readonly List<string> _gaps = [];

	/// <summary>Creates empty values for a schema. Nothing is set yet.</summary>
	/// <param name="schema">The schema the values follow.</param>
	public TemplateValues(TemplateSchema schema)
	{
		ArgumentNullException.ThrowIfNull(schema);

		Schema = schema;
		_texts = new string?[schema.SlotList.Count];
		_numbers = new double[schema.SlotList.Count];
		_flags = new bool[schema.SlotList.Count];
		_properties = new string?[schema.PropertyCount];
		_people = new PronounSet?[schema.SlotList.Count];
		_forms = new PronounForms?[schema.SlotList.Count];
		_nouns = new Noun?[schema.SlotList.Count];
		Clear();
	}

	/// <summary>The schema the values follow.</summary>
	public TemplateSchema Schema { get; }

	internal bool TrackGaps { get; set; }

	/// <summary>Sets a text slot, or picks the value of a one-of slot.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="value">The text, or one of the declared values.</param>
	public TemplateValues Set(string name, string value)
	{
		ArgumentNullException.ThrowIfNull(value);

		SlotInfo slot = Find(name);

		if (slot.Kind is not (SlotKind.Text or SlotKind.OneOf))
		{
			throw WrongType(slot, "text", nameof(name));
		}

		if (slot.Kind == SlotKind.OneOf && Array.IndexOf(slot.Values, value) < 0)
		{
			throw new ArgumentException(
				$"\"{value}\" is not a value of {name}, which is one of: {string.Join(", ", slot.Values)}.",
				nameof(value)
			);
		}

		_texts[slot.Id] = value;

		return this;
	}

	/// <summary>Sets a flag slot.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="value">True or false.</param>
	public TemplateValues Set(string name, bool value)
	{
		SlotInfo slot = Find(name);

		if (slot.Kind != SlotKind.Flag)
		{
			throw WrongType(slot, "a flag", nameof(name));
		}

		_flags[slot.Id] = value;

		return this;
	}

	/// <summary>Sets a number slot.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="value">The number, inside the slot's declared range.</param>
	public TemplateValues Set(string name, double value)
	{
		SlotInfo slot = Find(name);

		if (slot.Kind != SlotKind.Number)
		{
			throw WrongType(slot, "a number", nameof(name));
		}

		if (!double.IsFinite(value) || value < slot.Min || value > slot.Max)
		{
			throw new ArgumentOutOfRangeException(
				nameof(value),
				value,
				$"{name} must be a number from {Limit(slot.Min)} to {Limit(slot.Max)}."
			);
		}

		_numbers[slot.Id] = value;

		return this;
	}

	/// <summary>Sets a person slot of an English schema: the name and the pronouns its forms and verbs follow.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="personName">The person's name, such as "Maren".</param>
	/// <param name="pronouns">The pronoun set, such as <c>Languages.English.Pronouns.She</c>.</param>
	public TemplateValues Person(string name, string personName, PronounSet pronouns)
	{
		ArgumentNullException.ThrowIfNull(personName);
		ArgumentNullException.ThrowIfNull(pronouns);

		SlotInfo slot = FindPerson(name);

		if (Schema.Language is not English)
		{
			throw new ArgumentException(
				$"{name} is in a {Schema.Language.Name} schema; give it the PronounForms of that language, such as Languages.{Schema.Language.Name}.Pronouns.She.",
				nameof(pronouns)
			);
		}

		_texts[slot.Id] = personName;
		_people[slot.Id] = pronouns;
		_forms[slot.Id] = null;

		return this;
	}

	/// <summary>Sets a person slot of a schema in another language than English: the name and its <see cref="PronounForms" />.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="personName">The person's name.</param>
	/// <param name="pronouns">The pronoun forms, such as <c>Languages.French.Pronouns.She</c>.</param>
	public TemplateValues Person(string name, string personName, PronounForms pronouns)
	{
		ArgumentNullException.ThrowIfNull(personName);
		ArgumentNullException.ThrowIfNull(pronouns);

		SlotInfo slot = FindPerson(name);

		if (Schema.Language is English)
		{
			throw new ArgumentException(
				$"{name} is in an English schema; give it a PronounSet, such as Languages.English.Pronouns.She.",
				nameof(pronouns)
			);
		}

		_texts[slot.Id] = personName;
		_people[slot.Id] = null;
		_forms[slot.Id] = pronouns;

		return this;
	}

	/// <summary>
	/// Sets a noun slot: the noun with the facts its language needs, such as the Gender and Plural of a French or
	/// German noun or the Counter of a Japanese one.
	/// </summary>
	/// <param name="name">The slot name.</param>
	/// <param name="noun">The noun. Its text is what <c>{name}</c> shows.</param>
	public TemplateValues Noun(string name, Noun noun)
	{
		ArgumentNullException.ThrowIfNull(noun);

		SlotInfo slot = Find(name);

		if (slot.Kind != SlotKind.Noun)
		{
			throw new ArgumentException(
				$"{name} is {slot.Describe()}, not a noun; Noun sets noun slots only.",
				nameof(name)
			);
		}

		_texts[slot.Id] = noun.Text ?? string.Empty;
		_nouns[slot.Id] = noun;

		return this;
	}

	/// <summary>Sets a property of a text slot, such as the <c>obj</c> in {target.obj}.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="property">The property name.</param>
	/// <param name="value">The text.</param>
	public TemplateValues SetProperty(string name, string property, string value)
	{
		ArgumentNullException.ThrowIfNull(property);
		ArgumentNullException.ThrowIfNull(value);

		SlotInfo slot = Find(name);
		int id = slot.Kind == SlotKind.Text ? slot.FindProperty(property) : -1;

		if (id < 0)
		{
			string known =
				slot.Properties.Length == 0 ? "none" : string.Join(", ", slot.Properties);

			throw new ArgumentException(
				$"{name} has no property {property}. Its properties: {known}.",
				nameof(property)
			);
		}

		_properties[id] = value;

		return this;
	}

	/// <summary>Forgets every value, so the instance can be filled again.</summary>
	public TemplateValues Clear()
	{
		Array.Clear(_texts);
		Array.Clear(_flags);
		Array.Clear(_properties);
		Array.Clear(_people);
		Array.Clear(_forms);
		Array.Clear(_nouns);
		_gaps.Clear();
		Array.Fill(_numbers, double.NaN);

		return this;
	}

	internal void SetTextById(int slot, string value) => _texts[slot] = value;

	internal void SetPersonById(int slot, string name, PronounSet? pronouns, PronounForms? forms)
	{
		_texts[slot] = name;
		_people[slot] = pronouns;
		_forms[slot] = forms;
	}

	internal PronounForms? FormsOf(int slot) => _forms[slot];

	internal Noun? NounOf(int slot) => _nouns[slot];

	internal void NoteGap(string member)
	{
		if (TrackGaps)
		{
			_gaps.Add(member);
		}
	}

	internal IReadOnlyList<string> TakeGaps()
	{
		string[] gaps = [.. _gaps.Distinct()];
		_gaps.Clear();

		return gaps;
	}

	internal PronounSet? PronounsOf(int slot) => _people[slot];

	internal string PersonForm(int slot, PersonMember member)
	{
		if (member == PersonMember.Name)
		{
			return Text(slot);
		}

		if (_people[slot] is PronounSet pronouns)
		{
			return PersonMembers.Form(member, pronouns);
		}

		return _forms[slot] is PronounForms forms
			? PersonMembers.Form(member, forms)
			: string.Empty;
	}

	internal void SetNounById(int slot, Noun? noun)
	{
		_texts[slot] = noun?.Text ?? string.Empty;
		_nouns[slot] = noun;
	}

	internal void SetNumberById(int slot, double value) => _numbers[slot] = value;

	internal void SetFlagById(int slot, bool value) => _flags[slot] = value;

	internal void SetPropertyById(int property, string value) => _properties[property] = value;

	/// <inheritdoc />
	public bool GetFlag(string name) => _flags[Typed(name, SlotKind.Flag, "a flag").Id];

	/// <inheritdoc />
	public double GetNumber(string name) => _numbers[Typed(name, SlotKind.Number, "a number").Id];

	/// <inheritdoc />
	public string GetText(string name)
	{
		SlotInfo slot = Find(name);

		return slot.Kind is SlotKind.Text or SlotKind.OneOf
			? Text(slot.Id)
			: throw WrongType(slot, "text", nameof(name));
	}

	bool IValueSource.FlagAt(int slot) => _flags[slot];

	double IValueSource.NumberAt(int slot) => _numbers[slot];

	string IValueSource.TextAt(int slot) => Text(slot);

	internal bool Flag(int slot) => _flags[slot];

	internal double Number(int slot) => _numbers[slot];

	internal string Text(int slot) => _texts[slot] ?? string.Empty;

	internal string Display(int slot, int property)
	{
		if (property >= 0)
		{
			return _properties[property] ?? string.Empty;
		}

		return Schema.SlotList[slot].Kind switch
		{
			SlotKind.Number => double.IsNaN(_numbers[slot])
				? string.Empty
				: TemplateSyntax.FormatNumber(_numbers[slot]),
			SlotKind.Flag => _flags[slot] ? "true" : "false",
			_ => _texts[slot] ?? string.Empty,
		};
	}

	internal bool IsFilled(DimKey key) => Display(key.Slot, key.Property).Length > 0;

	private static string Limit(double? limit) =>
		limit is double value ? TemplateSyntax.FormatNumber(value) : "any";

	private static ArgumentException WrongType(SlotInfo slot, string given, string parameter) =>
		new(
			slot.Kind == SlotKind.Person
					? $"{slot.Name} is a person; set it with Person(name, personName, pronouns), not as {given}."
				: slot.Kind == SlotKind.Noun
					? $"{slot.Name} is a noun; set it with Noun(name, noun), not as {given}."
				: $"{slot.Name} is {slot.Describe()}; it cannot be set to {given}.",
			parameter
		);

	private SlotInfo FindPerson(string name)
	{
		SlotInfo slot = Find(name);

		return slot.Kind == SlotKind.Person
			? slot
			: throw new ArgumentException(
				$"{name} is {slot.Describe()}, not a person; Person sets person slots only.",
				nameof(name)
			);
	}

	private SlotInfo Typed(string name, SlotKind kind, string expected)
	{
		SlotInfo slot = Find(name);

		return slot.Kind == kind ? slot : throw WrongType(slot, expected, nameof(name));
	}

	private SlotInfo Find(string name)
	{
		if (Schema.TryGetSlot(name, out SlotInfo? slot))
		{
			return slot;
		}

		string? close = Suggest.Closest(name, Schema.SlotList.Select(item => item.Name));

		throw new ArgumentException(
			close is null
				? $"The schema has no slot {name}."
				: $"The schema has no slot {name}. Did you mean {close}?",
			nameof(name)
		);
	}
}
