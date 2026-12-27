using Auxil.Conditions;

namespace Auxil.Formulas;

/// <summary>
/// The numbers a <see cref="Formula" /> is worked out with, checked against a <see cref="FormulaSchema" /> as they are
/// set: an undeclared name or a number out of range throws at once. Reuse one instance by setting new values; it is
/// not thread-safe.
/// </summary>
/// <example>
/// <code>
/// FormulaValues values = new FormulaValues(schema).Set("level", 5).Set("strength", 14);
/// </code>
/// </example>
[PublicAPI]
public sealed class FormulaValues
{
	private readonly ConditionValues _numbers;

	/// <summary>Creates empty values for a schema. Nothing is set yet.</summary>
	/// <param name="schema">The schema the values follow.</param>
	public FormulaValues(FormulaSchema schema)
	{
		ArgumentNullException.ThrowIfNull(schema);

		Schema = schema;
		_numbers = new ConditionValues(schema.Slots);
	}

	/// <summary>The schema the values follow.</summary>
	public FormulaSchema Schema { get; }

	/// <summary>Sets a number.</summary>
	/// <param name="name">The declared name.</param>
	/// <param name="value">The number. Finite and inside the declared range.</param>
	public FormulaValues Set(string name, double value)
	{
		_numbers.Set(name, value);

		return this;
	}

	/// <summary>Forgets every number, so the instance can be filled again.</summary>
	public FormulaValues Clear()
	{
		_numbers.Clear();

		return this;
	}

	/// <summary>The number of a slot, or NaN when it is not set.</summary>
	internal double At(int slot) => ((IValueSource)_numbers).NumberAt(slot);
}
