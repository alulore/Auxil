using Auxil.Common;

namespace Auxil.Tests.Data;

/// <summary>An NPC definition for the registry tests, which points at places and at other NPCs.</summary>
[IdKind("npc")]
internal sealed class RegNpc
{
	public Id<RegNpc> Id { get; init; }

	public string Name { get; init; } = string.Empty;

	public int Age { get; init; }

	public Id<RegPlace>? Home { get; init; }

	public List<Id<RegPlace>> Haunts { get; init; } = [];

	public Dictionary<Id<RegNpc>, int> Trust { get; init; } = [];

	public RegNpcBelongings? Belongings { get; init; }
}
