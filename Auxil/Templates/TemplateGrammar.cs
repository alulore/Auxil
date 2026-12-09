using System.Diagnostics.CodeAnalysis;
using Auxil.Language;

namespace Auxil.Templates;

internal static class TemplateGrammar
{
	private static readonly SlotKind[] TextOnly = [SlotKind.Text, SlotKind.OneOf];
	private static readonly SlotKind[] NumberOnly = [SlotKind.Number];
	private static readonly GrammarArg[] NoArgs = [];
	private static readonly GrammarArg[] NounArg = [GrammarArg.Word];

	internal static readonly GrammarMember[] Members =
	[
		new()
		{
			Name = "with_article",
			Kinds = TextOnly,
			Args = NoArgs,
			MinArgs = 0,
			Usages = ["with_article"],
			Apply = static (_, _, _, value, _) =>
				GrammarForms.Blank(value) ? value : Languages.English.WithArticle(value),
		},
		new()
		{
			Name = "plural",
			Kinds = TextOnly,
			Args = [GrammarArg.Count],
			MinArgs = 0,
			Usages = ["plural", "plural(count)"],
			Apply = static (_, _, _, value, args) => GrammarForms.Plural(value, args),
		},
		new()
		{
			Name = "owner",
			Kinds = [SlotKind.Text, SlotKind.OneOf, SlotKind.Person],
			Args = NoArgs,
			MinArgs = 0,
			Usages = ["owner"],
			Apply = static (_, _, _, value, _) =>
				GrammarForms.Blank(value) ? value : Languages.English.Possessive(value),
		},
		new()
		{
			Name = "title_case",
			Kinds = TextOnly,
			Args = NoArgs,
			MinArgs = 0,
			Usages = ["title_case"],
			Apply = static (_, _, _, value, _) =>
				GrammarForms.Blank(value) ? value : Languages.English.TitleCase(value),
		},
		new()
		{
			Name = "verb",
			Kinds = [SlotKind.Text, SlotKind.OneOf, SlotKind.Number, SlotKind.Person],
			Args = NounArg,
			MinArgs = 1,
			Usages = ["verb(\"word\")"],
			Apply = static (_, kind, person, value, args) =>
				GrammarForms.Verb(kind, person, value, args),
		},
		new()
		{
			Name = "in_words",
			Kinds = NumberOnly,
			Args = NoArgs,
			MinArgs = 0,
			OnlyLanguage = null,
			Usages = ["in_words"],
			Apply = static (language, _, _, value, _) =>
				GrammarForms.Spell(language, value, SpellStyle.Cardinal),
		},
		new()
		{
			Name = "ordinal",
			Kinds = NumberOnly,
			Args = NoArgs,
			MinArgs = 0,
			OnlyLanguage = null,
			Usages = ["ordinal"],
			Apply = static (language, _, _, value, _) =>
				GrammarForms.Spell(language, value, SpellStyle.OrdinalDigits),
		},
		new()
		{
			Name = "ordinal_in_words",
			Kinds = NumberOnly,
			Args = NoArgs,
			MinArgs = 0,
			OnlyLanguage = null,
			Usages = ["ordinal_in_words"],
			Apply = static (language, _, _, value, _) =>
				GrammarForms.Spell(language, value, SpellStyle.OrdinalWords),
		},
		new()
		{
			Name = "roughly",
			Kinds = NumberOnly,
			Args = NounArg,
			MinArgs = 0,
			Usages = ["roughly", "roughly(\"noun\")"],
			Apply = static (_, _, _, value, args) => GrammarForms.Roughly(value, args),
		},
		new()
		{
			Name = "count",
			Kinds = NumberOnly,
			Args = NounArg,
			MinArgs = 1,
			Usages = ["count(\"noun\")"],
			Apply = static (_, _, _, value, args) => GrammarForms.Counted(value, args, false),
		},
		new()
		{
			Name = "count_in_words",
			Kinds = NumberOnly,
			Args = NounArg,
			MinArgs = 1,
			Usages = ["count_in_words(\"noun\")"],
			Apply = static (_, _, _, value, args) => GrammarForms.Counted(value, args, true),
		},
		new()
		{
			Name = "time_ago",
			Kinds = NumberOnly,
			Args = NoArgs,
			MinArgs = 0,
			Usages = ["time_ago"],
			Apply = static (_, _, _, value, _) => GrammarForms.Time(value, false),
		},
		new()
		{
			Name = "time_from_now",
			Kinds = NumberOnly,
			Args = NoArgs,
			MinArgs = 0,
			Usages = ["time_from_now"],
			Apply = static (_, _, _, value, _) => GrammarForms.Time(value, true),
		},
		Particle("topic", static word => Languages.Korean.Topic(word)),
		Particle("as_subject", static word => Languages.Korean.Subject(word)),
		Particle("as_object", static word => Languages.Korean.Object(word)),
		Particle("and", static word => Languages.Korean.And(word)),
		Particle("with", static word => Languages.Korean.With(word)),
		Particle("direction", static word => Languages.Korean.Direction(word)),
		Particle("or", static word => Languages.Korean.Or(word)),
		Particle("and_informal", static word => Languages.Korean.AndInformal(word)),
	];

	internal static bool TryFind(string name, [MaybeNullWhen(false)] out GrammarMember member)
	{
		member = Members.FirstOrDefault(item => item.Name == name);

		return member is not null;
	}

	private static GrammarMember Particle(string name, Func<string, string> attach) =>
		new()
		{
			Name = name,
			Kinds = [SlotKind.Text, SlotKind.OneOf, SlotKind.Person],
			Args = NoArgs,
			MinArgs = 0,
			OnlyLanguage = "ko",
			Usages = [name],
			Apply = (_, _, _, value, _) => GrammarForms.Blank(value) ? value : attach(value),
		};

	internal static bool IsMember(string name) => Members.Any(item => item.Name == name);

	internal static IEnumerable<GrammarMember> For(SlotKind kind, ILanguage language) =>
		Members.Where(member => member.Kinds.Contains(kind) && member.Supports(language));
}
