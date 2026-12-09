using Auxil.Language;

namespace Auxil.Templates;

internal static class PersonMembers
{
	private static readonly (string Name, PersonMember Member)[] All =
	[
		("name", PersonMember.Name),
		("subject", PersonMember.Subject),
		("object", PersonMember.Object),
		("possessive", PersonMember.Possessive),
		("possessive_alone", PersonMember.PossessiveAlone),
		("reflexive", PersonMember.Reflexive),
		("is", PersonMember.Is),
		("was", PersonMember.Was),
		("has", PersonMember.Has),
	];

	internal static IEnumerable<string> Names => All.Select(item => item.Name);

	internal static bool TryFind(string name, out PersonMember member)
	{
		member = All.FirstOrDefault(item => item.Name == name).Member;

		return member != PersonMember.None;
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
}
