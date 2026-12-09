using Auxil.Common;

namespace Auxil.Tests.Data;

/// <summary>A nested object inside an NPC definition that holds an id.</summary>
internal sealed class RegNpcBelongings
{
	public Id<RegPlace>? Stall { get; init; }
}
