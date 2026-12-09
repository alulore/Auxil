namespace Auxil.Language.Segments;

/// <summary>A suffix of a stemming step and what replaces it.</summary>
/// <param name="Text">The suffix.</param>
/// <param name="Replacement">What replaces the suffix, empty to delete it.</param>
internal sealed record StemSuffix(string Text, string Replacement);
