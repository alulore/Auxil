namespace Auxil.Pathfinding;

/// <summary>Knobs for a <see cref="Pathfinder"/>. The defaults are suitable for most uses.</summary>
public sealed class PathfinderOptions
{
	/// <summary>
	/// Shorten the route with straight-line shortcuts wherever the map allows it. On by default,
	/// which turns a staircase of single steps into a few waypoints. Only applied over normal
	/// ground, so terrain costs are never ignored.
	/// </summary>
	public bool Smooth { get; set; } = true;

	/// <summary>
	/// The most tiles one query may expand before giving up with
	/// <see cref="PathStatus.LimitReached"/>; null (the default) means no limit. Use it to bound
	/// the cost of queries to far or unreachable goals. For <see cref="PathfinderAlgorithm.HpaStar"/>
	/// it counts entrances of the cluster graph, and local searches inside a cluster are not counted.
	/// </summary>
	public int? MaxExpansions
	{
		get;
		set
		{
			if (value is { } limit)
			{
				ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1, nameof(value));
			}

			field = value;
		}
	}
}
