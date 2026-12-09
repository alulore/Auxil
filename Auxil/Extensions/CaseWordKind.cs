namespace Auxil.Extensions;

/// <summary>The role a character plays when text is split into words for casing.</summary>
internal enum CaseWordKind
{
	/// <summary>Not a letter or number, so it ends the current word.</summary>
	Separator,

	/// <summary>An uppercase or titlecase letter.</summary>
	Upper,

	/// <summary>A lowercase letter, or a letter that has no case.</summary>
	Lower,

	/// <summary>A number.</summary>
	Digit,
}
