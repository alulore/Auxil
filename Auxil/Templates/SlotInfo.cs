namespace Auxil.Templates;

internal sealed class SlotInfo
{
	internal SlotInfo(
		int id,
		string name,
		SlotKind kind,
		string[] properties,
		int[] propertyIds,
		double? min,
		double? max,
		string[] values
	)
	{
		Id = id;
		Name = name;
		Kind = kind;
		Properties = properties;
		PropertyIds = propertyIds;
		Min = min;
		Max = max;
		Values = values;
	}

	internal int Id { get; }

	internal string Name { get; }

	internal SlotKind Kind { get; }

	internal string[] Properties { get; }

	internal int[] PropertyIds { get; }

	internal double? Min { get; }

	internal double? Max { get; }

	internal string[] Values { get; }

	internal int FindProperty(string name)
	{
		int index = Array.IndexOf(Properties, name);

		return index < 0 ? -1 : PropertyIds[index];
	}

	internal string Describe() =>
		Kind switch
		{
			SlotKind.Flag => "a flag",
			SlotKind.Number => "a number",
			SlotKind.Person => "a person",
			SlotKind.Noun => "a noun",
			SlotKind.OneOf => $"one of: {string.Join(", ", Values)}",
			_ => "text",
		};
}
