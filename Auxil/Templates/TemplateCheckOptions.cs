namespace Auxil.Templates;

/// <summary>Options for <see cref="TemplateCheck" />.</summary>
[PublicAPI]
public sealed record TemplateCheckOptions
{
	/// <summary>
	/// The most input combinations tried per template. Beyond this the combinations are sampled with
	/// a fixed seed, and unreached branches are no longer reported.
	/// </summary>
	public int MaxCombinations { get; init; } = 4096;

	/// <summary>The seed used to sample combinations when there are more than <see cref="MaxCombinations" />.</summary>
	public ulong Seed { get; init; } = 0x7E3A_91C5;

	/// <summary>The text used for text slots that have a value.</summary>
	public string SampleText { get; init; } = "Sample";

	/// <summary>Reports text slots that can be empty but are not inside an optional (C008). Off by default.</summary>
	public bool ReportEmptySlots { get; init; }
}
