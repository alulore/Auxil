namespace Auxil.Conditions;

/// <summary>
/// One declared argument of a condition function: <see cref="Flag" />, <see cref="Number" />, <see cref="Text" />
/// or <see cref="OneOf" />, which only accepts the values you list.
/// </summary>
[PublicAPI]
public sealed class ConditionArg
{
	private ConditionArg(ConditionArgKind kind, string[] values)
	{
		Kind = kind;
		Values = values;
	}

	/// <summary>A flag slot.</summary>
	public static ConditionArg Flag { get; } = new(ConditionArgKind.Flag, []);

	/// <summary>A number or a number slot.</summary>
	public static ConditionArg Number { get; } = new(ConditionArgKind.Number, []);

	/// <summary>Quoted text or a text or one-of slot.</summary>
	public static ConditionArg Text { get; } = new(ConditionArgKind.Text, []);

	/// <summary>What the argument is.</summary>
	public ConditionArgKind Kind { get; }

	/// <summary>The allowed values of a one-of argument; empty for the other kinds.</summary>
	public IReadOnlyList<string> Values { get; }

	/// <summary>An argument that is one of the listed values, written bare or quoted, such as <c>knows(rumour)</c>.</summary>
	/// <param name="values">The allowed values. At least one, no duplicates.</param>
	public static ConditionArg OneOf(params string[] values)
	{
		ArgumentNullException.ThrowIfNull(values);

		if (
			values.Length == 0
			|| values.Any(value => value is null)
			|| values.Distinct(StringComparer.Ordinal).Count() != values.Length
		)
		{
			throw new ArgumentException(
				"A one-of argument needs at least one value, set and different.",
				nameof(values)
			);
		}

		return new ConditionArg(ConditionArgKind.OneOf, [.. values]);
	}

	internal string Describe() =>
		Kind switch
		{
			ConditionArgKind.Flag => "a flag slot",
			ConditionArgKind.Number => "a number or a number slot",
			ConditionArgKind.Text => "quoted text or a text slot",
			_ => $"one of: {string.Join(", ", Values)}",
		};
}
