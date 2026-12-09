using Auxil.Language;

namespace Auxil.Templates;

internal sealed class GrammarMember
{
	internal required string Name { get; init; }

	internal required SlotKind[] Kinds { get; init; }

	internal required GrammarArg[] Args { get; init; }

	internal required int MinArgs { get; init; }

	internal required string[] Usages { get; init; }

	internal required GrammarApply Apply { get; init; }

	internal string[] EnglishUsages { get; init; } = [];

	internal string[]? Languages { get; init; } = ["en"];

	internal string[]? NounLanguages { get; init; }

	internal string[]? LanguagesFor(SlotKind kind) =>
		kind == SlotKind.Noun && NounLanguages is not null ? NounLanguages : Languages;

	internal bool Supports(ILanguage language, SlotKind kind) =>
		LanguagesFor(kind) is not string[] codes || codes.Contains(language.Code);

	internal IEnumerable<string> UsagesIn(ILanguage language) =>
		language is English ? Usages.Concat(EnglishUsages) : Usages;

	internal TransformInfo Bind(ILanguage language, SlotKind kind, int argCount) =>
		new(-1, Name, argCount, (value, args) =>
			Apply(language, kind, default, value, args) ?? string.Empty
		)
		{
			Grammar = (context, value, args) => Apply(language, kind, context, value, args),
		};
}
