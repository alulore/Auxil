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
			CapitalizeFirst = false,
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

	/// <summary>Makes the first letter of the text upper case.</summary>
	public bool CapitalizeFirst { get; init; } = true;

	internal bool IsOff =>
		!CollapseSpaces
		&& !TightPunctuation
		&& !CollapseCommas
		&& !TightBrackets
		&& !Trim
		&& !CapitalizeFirst;
}
