namespace Auxil.Language;

/// <summary>How <see cref="ILanguage.JoinList" /> joins the last items of a list.</summary>
[PublicAPI]
public enum ListStyle
{
	/// <summary>"A, B, and C": the usual list with "and".</summary>
	And,

	/// <summary>"A, B, or C": a list of alternatives.</summary>
	Or,

	/// <summary>"A, B, C": a list of values, using the CLDR unit pattern of the language.</summary>
	Unit,
}
