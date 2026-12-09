namespace Auxil.Tests.Language;

/// <summary>The CLDR samples of one plural category of one language.</summary>
/// <param name="Language">The language code.</param>
/// <param name="Ordinal">True for ordinal samples, false for cardinal ones.</param>
/// <param name="Category">The lowercase category name.</param>
/// <param name="Integers">The whole number samples, as written.</param>
/// <param name="Decimals">The decimal samples, as written; trailing zeros count.</param>
internal sealed record PluralSampleSet(
	string Language,
	bool Ordinal,
	string Category,
	string[] Integers,
	string[] Decimals
);
