using Auxil.Common;

namespace Auxil.Tests.Common;

/// <summary>A record that holds ids, to test JSON round trips.</summary>
internal sealed record IdHolder(
	Id<IdNpc> Owner,
	Id<IdPlace>? Home,
	List<Id<IdPlace>> Visited,
	Dictionary<Id<IdNpc>, int> Trust
);
