namespace Auxil.Language;

/// <summary>How <see cref="English.Possessive" /> writes the possessive of a singular noun that ends in s.</summary>
[PublicAPI]
public enum PossessiveStyle
{
	/// <summary>Always add apostrophe and s: "James's".</summary>
	AddApostropheS,

	/// <summary>Add only an apostrophe after an s: "James'". Nouns that do not end in s still take 's.</summary>
	ApostropheOnlyAfterS,
}
