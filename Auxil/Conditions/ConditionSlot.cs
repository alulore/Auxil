namespace Auxil.Conditions;

internal sealed class ConditionSlot
{
	internal ConditionSlot(
		int id,
		string name,
		ConditionKind kind,
		double? min,
		double? max,
		string[] values,
		string description
	)
	{
		Id = id;
		Name = name;
		Kind = kind;
		Min = min;
		Max = max;
		Values = values;
		Description = description;
	}

	internal int Id { get; }

	internal string Name { get; }

	internal ConditionKind Kind { get; }

	internal double? Min { get; }

	internal double? Max { get; }

	internal string[] Values { get; }

	internal string Description { get; }

	internal string Describe() =>
		Kind switch
		{
			ConditionKind.Flag => "a flag",
			ConditionKind.Number => "a number",
			ConditionKind.OneOf => $"one of: {string.Join(", ", Values)}",
			ConditionKind.Other => Description,
			_ => "text",
		};

	internal void CheckNumber(double value, string parameter)
	{
		if (!double.IsFinite(value) || value < Min || value > Max)
		{
			throw new ArgumentOutOfRangeException(
				parameter,
				value,
				$"{Name} must be a number from {Limit(Min)} to {Limit(Max)}."
			);
		}
	}

	internal void CheckOneOf(string value, string parameter)
	{
		if (Kind == ConditionKind.OneOf && Array.IndexOf(Values, value) < 0)
		{
			throw new ArgumentException(
				$"\"{value}\" is not a value of {Name}, which is one of: {string.Join(", ", Values)}.",
				parameter
			);
		}
	}

	private static string Limit(double? limit) =>
		limit is double value ? ConditionSyntax.FormatNumber(value) : "any";
}
