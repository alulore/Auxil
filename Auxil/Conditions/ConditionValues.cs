namespace Auxil.Conditions;

/// <summary>
/// The values a <see cref="Condition" /> is checked with, validated against a <see cref="ConditionSchema" /> as
/// they are set: an undeclared name, a value of the wrong type or a value out of range throws at once. Reuse one
/// instance by setting new values; it is not thread-safe.
/// </summary>
[PublicAPI]
public sealed class ConditionValues : IValueSource
{
	private readonly string?[] _texts;
	private readonly double[] _numbers;
	private readonly bool[] _flags;

	/// <summary>Creates empty values for a schema. Nothing is set yet.</summary>
	/// <param name="schema">The schema the values follow.</param>
	public ConditionValues(ConditionSchema schema)
	{
		ArgumentNullException.ThrowIfNull(schema);

		Schema = schema;
		_texts = new string?[schema.SlotList.Count];
		_numbers = new double[schema.SlotList.Count];
		_flags = new bool[schema.SlotList.Count];
		Clear();
	}

	/// <summary>The schema the values follow.</summary>
	public ConditionSchema Schema { get; }

	/// <summary>Sets a text slot, or picks the value of a one-of slot.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="value">The text, or one of the declared values.</param>
	public ConditionValues Set(string name, string value)
	{
		ArgumentNullException.ThrowIfNull(value);

		ConditionSlot slot = Schema.Require(name, ConditionKind.Text, "text");
		slot.CheckOneOf(value, nameof(value));
		_texts[slot.Id] = value;

		return this;
	}

	/// <summary>Sets a flag slot.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="value">True or false.</param>
	public ConditionValues Set(string name, bool value)
	{
		_flags[Schema.Require(name, ConditionKind.Flag, "a flag").Id] = value;

		return this;
	}

	/// <summary>Sets a number slot.</summary>
	/// <param name="name">The slot name.</param>
	/// <param name="value">The number, inside the slot's declared range.</param>
	public ConditionValues Set(string name, double value)
	{
		ConditionSlot slot = Schema.Require(name, ConditionKind.Number, "a number");
		slot.CheckNumber(value, nameof(value));
		_numbers[slot.Id] = value;

		return this;
	}

	/// <summary>Forgets every value, so the instance can be filled again. An unset number is NaN, which no comparison matches.</summary>
	public ConditionValues Clear()
	{
		Array.Clear(_texts);
		Array.Clear(_flags);
		Array.Fill(_numbers, double.NaN);

		return this;
	}

	/// <inheritdoc />
	public bool GetFlag(string name) =>
		_flags[Schema.Require(name, ConditionKind.Flag, "a flag").Id];

	/// <inheritdoc />
	public double GetNumber(string name) =>
		_numbers[Schema.Require(name, ConditionKind.Number, "a number").Id];

	/// <inheritdoc />
	public string GetText(string name) =>
		_texts[Schema.Require(name, ConditionKind.Text, "text").Id] ?? string.Empty;

	bool IValueSource.FlagAt(int slot) => _flags[slot];

	double IValueSource.NumberAt(int slot) => _numbers[slot];

	string IValueSource.TextAt(int slot) => _texts[slot] ?? string.Empty;
}
