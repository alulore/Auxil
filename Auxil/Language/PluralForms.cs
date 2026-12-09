namespace Auxil.Language;

/// <summary>
/// The words of one noun (or phrase) for each CLDR plural category. Only <see cref="Other" /> is required, and any
/// category without a form uses it. Pass it to <see cref="ILanguage.ByCount(long, PluralForms)" />.
/// </summary>
[PublicAPI]
public sealed record PluralForms
{
	/// <summary>The form for every category that has none of its own. Every language has this category.</summary>
	public required string Other { get; init; }

	/// <summary>The form for <see cref="PluralCategory.Zero" />, for languages that have it.</summary>
	public string? Zero { get; init; }

	/// <summary>The form for <see cref="PluralCategory.One" />.</summary>
	public string? One { get; init; }

	/// <summary>The form for <see cref="PluralCategory.Two" />, for languages with a dual.</summary>
	public string? Two { get; init; }

	/// <summary>The form for <see cref="PluralCategory.Few" />, such as 2 to 4 in Russian.</summary>
	public string? Few { get; init; }

	/// <summary>The form for <see cref="PluralCategory.Many" />, such as 5 to 20 in Russian.</summary>
	public string? Many { get; init; }

	/// <summary>The form for a category, or <see cref="Other" /> when that category has none.</summary>
	/// <param name="category">The plural category.</param>
	public string Of(PluralCategory category) =>
		(
			category switch
			{
				PluralCategory.Zero => Zero,
				PluralCategory.One => One,
				PluralCategory.Two => Two,
				PluralCategory.Few => Few,
				PluralCategory.Many => Many,
				_ => null,
			}
		) ?? Other;
}
