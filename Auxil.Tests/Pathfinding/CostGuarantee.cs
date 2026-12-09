namespace Auxil.Tests.Pathfinding;

/// <summary>How close to the cheapest route an algorithm promises to be.</summary>
public enum CostGuarantee
{
	/// <summary>The reported cost equals the cheapest possible cost.</summary>
	Optimal,

	/// <summary>The route is valid and never cheaper than optimal, but may cost more (no ratio is promised).</summary>
	Bounded,
}
