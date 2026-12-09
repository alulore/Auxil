using Auxil.Language;

namespace Auxil.Templates;

internal static class PersonMembers
{
	private static readonly (string Name, PersonMember Member, string? OnlyLanguage)[] All =
	[
		("name", PersonMember.Name, null),
		("subject", PersonMember.Subject, null),
		("object", PersonMember.Object, null),
		("possessive", PersonMember.Possessive, null),
		("possessive_alone", PersonMember.PossessiveAlone, null),
		("reflexive", PersonMember.Reflexive, null),
		("is", PersonMember.Is, "en"),
		("was", PersonMember.Was, "en"),
		("has", PersonMember.Has, "en"),
	];

	internal static IEnumerable<string> Names => All.Select(item => item.Name);

	internal static IEnumerable<string> NamesFor(ILanguage language) =>
		All.Where(item => Check(item.Member, language) == PersonAvailability.Ok)
			.Select(item => item.Name);

	internal static bool TryFind(string name, out PersonMember member)
	{
		member = All.FirstOrDefault(item => item.Name == name).Member;

		return member != PersonMember.None;
	}

	internal static string NameOf(PersonMember member) =>
		All.First(item => item.Member == member).Name;

	internal static string? OnlyLanguageOf(PersonMember member) =>
		All.First(item => item.Member == member).OnlyLanguage;

	internal static string[]? LanguagesOf(PersonMember member) =>
		OnlyLanguageOf(member) is string only ? [only] : null;

	internal static PersonAvailability Check(PersonMember member, ILanguage language)
	{
		string? only = OnlyLanguageOf(member);

		if (only is not null && language.Code != only)
		{
			return PersonAvailability.WrongLanguage;
		}

		return language is English || HasFixedForm(member, language)
			? PersonAvailability.Ok
			: PersonAvailability.NoFixedForm;
	}

	internal static string Form(PersonMember member, PronounSet pronouns) =>
		member switch
		{
			PersonMember.Subject => pronouns.Subject,
			PersonMember.Object => pronouns.Object,
			PersonMember.Possessive => pronouns.Possessive,
			PersonMember.PossessiveAlone => pronouns.PossessiveAlone,
			PersonMember.Reflexive => pronouns.Reflexive,
			PersonMember.Is => pronouns.Is,
			PersonMember.Was => pronouns.Was,
			PersonMember.Has => pronouns.Has,
			_ => string.Empty,
		};

	internal static string Form(PersonMember member, PronounForms pronouns) =>
		member switch
		{
			PersonMember.Subject => pronouns.Subject,
			PersonMember.Object => pronouns.Object,
			PersonMember.Possessive => pronouns.Possessive ?? string.Empty,
			PersonMember.PossessiveAlone => pronouns.PossessiveAlone ?? string.Empty,
			PersonMember.Reflexive => pronouns.Reflexive,
			_ => string.Empty,
		};

	internal static PronounCatalog? CatalogOf(ILanguage language) =>
		language switch
		{
			French french => french.Pronouns,
			German german => german.Pronouns,
			Russian russian => russian.Pronouns,
			Greek greek => greek.Pronouns,
			Japanese japanese => japanese.Pronouns,
			Korean korean => korean.Pronouns,
			Chinese chinese => chinese.Pronouns,
			_ => null,
		};

	private static bool HasFixedForm(PersonMember member, ILanguage language)
	{
		PronounCatalog? catalog = CatalogOf(language);

		if (
			catalog is null
			|| member is not (PersonMember.Possessive or PersonMember.PossessiveAlone)
		)
		{
			return true;
		}

		PronounForms?[] sets =
		[
			catalog.He,
			catalog.She,
			catalog.They,
			catalog.TheyFeminine,
			catalog.It,
			catalog.Neutral,
		];

		return sets.Any(set =>
			set is not null
			&& (member == PersonMember.Possessive ? set.Possessive : set.PossessiveAlone)
				is not null
		);
	}
}
