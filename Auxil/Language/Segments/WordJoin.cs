namespace Auxil.Language.Segments;

/// <summary>What the word break rules say about two neighbouring classes.</summary>
internal enum WordJoin : byte
{
	/// <summary>No rule joins the pair: there is a boundary (WB999).</summary>
	Break,

	/// <summary>The pair is never split.</summary>
	Always,

	/// <summary>Joined when a letter follows the second character (WB6).</summary>
	IfLetterFollows,

	/// <summary>Joined when a Hebrew letter follows the second character (WB7b).</summary>
	IfHebrewFollows,

	/// <summary>Joined when a digit follows the second character (WB12).</summary>
	IfNumberFollows,

	/// <summary>Joined when a letter comes before the first character (WB7).</summary>
	IfLetterPrecedes,

	/// <summary>Joined when a Hebrew letter comes before the first character (WB7c).</summary>
	IfHebrewPrecedes,

	/// <summary>Joined when a digit comes before the first character (WB11).</summary>
	IfNumberPrecedes,

	/// <summary>Two regional indicators: joined when an odd number of them came before (WB15, WB16).</summary>
	RegionalPair,
}
