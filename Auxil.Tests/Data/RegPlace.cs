using Auxil.Common;

namespace Auxil.Tests.Data;

/// <summary>A place definition for the registry tests.</summary>
[IdKind("place")]
internal sealed class RegPlace
{
	public Id<RegPlace> Id { get; init; }

	public string Name { get; init; } = string.Empty;
}
