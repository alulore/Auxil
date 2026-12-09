namespace Auxil.Tests.Language;

/// <summary>What a run over the official break test lines found.</summary>
/// <param name="Checked">How many lines were checked.</param>
/// <param name="Failures">The lines whose boundaries differ, with both boundary lists.</param>
internal sealed record SegmentReport(int Checked, List<string> Failures);
