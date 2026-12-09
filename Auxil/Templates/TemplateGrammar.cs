using System.Diagnostics.CodeAnalysis;
using Auxil.Language;

namespace Auxil.Templates;

internal static class TemplateGrammar
{
	private static readonly SlotKind[] TextOnly = [SlotKind.Text, SlotKind.OneOf];
	private static readonly SlotKind[] TextOrNoun = [SlotKind.Text, SlotKind.OneOf, SlotKind.Noun];
	private static readonly SlotKind[] NumberOnly = [SlotKind.Number];
	private static readonly GrammarArg[] NoArgs = [];
	private static readonly GrammarArg[] NounArg = [GrammarArg.Word];
	private static readonly GrammarArg[] CountedNoun = [GrammarArg.Noun];
	private static readonly string[] NounLanguages = ["en", "fr", "de"];

	internal static readonly GrammarMember[] Members =
	[
		new()
		{
			Name = "with_article",
			Kinds = TextOrNoun,
			Args = NoArgs,
			MinArgs = 0,
			Usages = ["with_article"],
			NounLanguages = NounLanguages,
			Apply = static (language, kind, context, value, _) =>
				kind == SlotKind.Noun ? NounForms.Article(language, context, false)
				: GrammarForms.Blank(value) ? value
				: Languages.English.WithArticle(value),
		},
		new()
		{
			Name = "with_definite_article",
			Kinds = [SlotKind.Noun],
			Args = NoArgs,
			MinArgs = 0,
			Usages = ["with_definite_article"],
			Languages = NounLanguages,
			Apply = static (language, _, context, _, _) =>
				NounForms.Article(language, context, true),
		},
		new()
		{
			Name = "plural",
			Kinds = TextOrNoun,
			Args = [GrammarArg.Count],
			MinArgs = 0,
			Usages = ["plural", "plural(count)"],
			NounLanguages = NounLanguages,
			Apply = static (language, kind, context, value, args) =>
				kind == SlotKind.Noun
					? NounForms.Plural(language, context, args)
					: GrammarForms.Plural(value, args),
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
			Name = "possessive_of",
			Kinds = [SlotKind.Person],
			Args = [GrammarArg.Noun, GrammarArg.Count],
			MinArgs = 1,
			Usages = ["possessive_of(noun)", "possessive_of(noun, count)"],
			Languages = NounLanguages,
			Apply = static (language, _, context, _, args) =>
				NounForms.PossessiveOf(language, context, args),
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
			Apply = static (_, kind, context, value, args) =>
				GrammarForms.Verb(kind, context.Pronouns, value, args),
		},
		new()
		{
			Name = "in_words",
			Kinds = NumberOnly,
			Args = NoArgs,
			MinArgs = 0,
			Languages = null,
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
			Languages = null,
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
			Languages = null,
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
			Args = CountedNoun,
			MinArgs = 1,
			Languages = ["en", "fr", "de", "ja", "zh"],
			Usages = ["count(noun)"],
			EnglishUsages = ["count(\"noun\")"],
			Apply = static (language, _, context, value, args) =>
				NounForms.Counted(language, context, value, args, false),
		},
		new()
		{
			Name = "count_in_words",
			Kinds = NumberOnly,
			Args = CountedNoun,
			MinArgs = 1,
			Languages = ["en", "fr", "de", "ja", "zh"],
			Usages = ["count_in_words(noun)"],
			EnglishUsages = ["count_in_words(\"noun\")"],
			Apply = static (language, _, context, value, args) =>
				NounForms.Counted(language, context, value, args, true),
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
			Languages = ["ko"],
			Usages = [name],
			Apply = (_, _, _, value, _) => GrammarForms.Blank(value) ? value : attach(value),
		};

	internal static bool IsMember(string name) => Members.Any(item => item.Name == name);

	internal static IEnumerable<GrammarMember> For(SlotKind kind, ILanguage language) =>
		Members.Where(member => member.Kinds.Contains(kind) && member.Supports(language, kind));
}
