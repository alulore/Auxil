namespace Auxil.Tests.Language;

/// <summary>What a run over the plural samples of one language found.</summary>
/// <param name="Checked">How many samples were checked.</param>
/// <param name="Mismatches">The samples that landed in the wrong category.</param>
internal sealed record PluralSampleReport(int Checked, List<string> Mismatches);
