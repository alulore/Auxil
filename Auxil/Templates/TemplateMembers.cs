namespace Auxil.Templates;

internal static class TemplateMembers
{
	internal static string KindName(SlotKind kind) =>
		kind switch
		{
			SlotKind.Flag => "flag",
			SlotKind.Number => "number",
			SlotKind.OneOf => "one-of",
			SlotKind.Person => "person",
			_ => "text",
		};

	internal static string KindList(IEnumerable<SlotKind> kinds) =>
		$"{string.Join(" or ", kinds.Select(KindName))} slots";

	internal static IEnumerable<string> Valid(TemplateSchema schema, SlotInfo slot, bool first)
	{
		SlotKind kind = first ? slot.Kind : SlotKind.Text;
		IEnumerable<string> own = first ? OwnMembers(slot) : [];

		return own.Concat(schema.TransformList.Select(Usage))
			.Concat(TemplateGrammar.For(kind, schema.Language).SelectMany(member => member.Usages));
	}

	internal static IEnumerable<string> Known(TemplateSchema schema, SlotInfo slot) =>
		slot
			.Properties.Concat(PersonMembers.Names)
			.Concat(schema.TransformList.Select(item => item.Name))
			.Concat(TemplateGrammar.Members.Select(member => member.Name));

	internal static string NameOf(string usage) => usage.Split('(')[0];

	internal static string Usage(TransformInfo transform) =>
		transform.ArgCount == 0
			? transform.Name
			: $"{transform.Name}({string.Join(", ", Enumerable.Repeat("\"text\"", transform.ArgCount))})";

	private static IEnumerable<string> OwnMembers(SlotInfo slot) =>
		slot.Kind switch
		{
			SlotKind.Text => slot.Properties,
			SlotKind.Person => PersonMembers.Names,
			_ => [],
		};
}
