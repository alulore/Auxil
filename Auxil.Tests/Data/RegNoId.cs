namespace Auxil.Tests.Data;

/// <summary>A definition type that has no id property, which cannot be loaded.</summary>
internal sealed class RegNoId
{
	public string Name { get; init; } = string.Empty;
}
