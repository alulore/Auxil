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

	internal string? OnlyLanguage { get; init; } = "en";

	internal bool Supports(ILanguage language) =>
		OnlyLanguage is null || language.Code == OnlyLanguage;

	internal TransformInfo Bind(ILanguage language, SlotKind kind, int argCount) =>
		new(-1, Name, argCount, (value, args) => Apply(language, kind, null, value, args))
		{
			Person =
				kind == SlotKind.Person
					? (person, value, args) => Apply(language, kind, person, value, args)
					: null,
		};
}
