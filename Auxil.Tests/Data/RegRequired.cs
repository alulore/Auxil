using Auxil.Common;

namespace Auxil.Tests.Data;

/// <summary>A definition type with required properties, to test the message for missing ones.</summary>
[IdKind("required")]
internal sealed class RegRequired
{
	public Id<RegRequired> Id { get; init; }

	public required string Name { get; init; }

	public required double Weight { get; init; }
}
