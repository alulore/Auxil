namespace Auxil.Templates;

/// <summary>Which clean-ups are applied to rendered text. All are culture-invariant.</summary>
[PublicAPI]
public sealed record TemplateTidy
{
	/// <summary>All clean-ups on.</summary>
	public static TemplateTidy Default { get; } = new();

	/// <summary>All clean-ups off.</summary>
	public static TemplateTidy None { get; } =
		new()
		{
			CollapseSpaces = false,
			TightPunctuation = false,
			CollapseCommas = false,
			TightBrackets = false,
			Trim = false,
			CapitalizeSentences = false,
		};

	/// <summary>Turns repeated spaces into one.</summary>
	public bool CollapseSpaces { get; init; } = true;

	/// <summary>Removes the space before <c>, . ! ? ; :</c>.</summary>
	public bool TightPunctuation { get; init; } = true;

	/// <summary>Turns <c>,,</c> into <c>,</c> and <c>, .</c> into <c>.</c>.</summary>
	public bool CollapseCommas { get; init; } = true;

	/// <summary>Removes the space after an opening bracket or quote and before a closing one.</summary>
	public bool TightBrackets { get; init; } = true;

	/// <summary>Removes white space from both ends.</summary>
	public bool Trim { get; init; } = true;

	/// <summary>
	/// Makes the first letter of every sentence upper case, with the schema language's
	/// <see cref="Auxil.Language.ILanguage.CapitalizeSentences" /> (which knows abbreviations such as "Mr."). Languages
	/// without case, such as Japanese, are unchanged.
	/// </summary>
	public bool CapitalizeSentences { get; init; } = true;

	internal bool IsOff =>
		!CollapseSpaces
		&& !TightPunctuation
		&& !CollapseCommas
		&& !TightBrackets
		&& !Trim
		&& !CapitalizeSentences;
}
