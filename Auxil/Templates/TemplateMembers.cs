using Auxil.Language;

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
			SlotKind.Noun => "noun",
			_ => "text",
		};

	internal static string KindList(IEnumerable<SlotKind> kinds) =>
		JoinOr(kinds.Select(KindName).ToArray()) + " slots";

	internal static string JoinOr(string[] items) =>
		items.Length == 1 ? items[0] : $"{string.Join(", ", items[..^1])} or {items[^1]}";

	internal static IEnumerable<string> Valid(TemplateSchema schema, SlotInfo slot, bool first)
	{
		SlotKind kind = first ? slot.Kind : SlotKind.Text;
		IEnumerable<string> own = first ? OwnMembers(slot, schema.Language) : [];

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

	private static IEnumerable<string> OwnMembers(SlotInfo slot, ILanguage language) =>
		slot.Kind switch
		{
			SlotKind.Text => slot.Properties,
			SlotKind.Person => PersonMembers.NamesFor(language),
			_ => [],
		};
}
