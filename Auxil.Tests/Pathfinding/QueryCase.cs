using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>
/// One start/goal question on a world, with the reference answer worked out up front by one
/// search from the start. Pass <c>shared</c> only for worlds nothing edits: the search is then kept
/// and reused by every other test that asks the same question of the same world.
/// </summary>
public sealed class QueryCase
{
	public QueryCase(
		PathWorldSpec spec,
		PathPoint start,
		PathPoint goal,
		CostGuarantee guarantee,
		string label,
		bool shared = false
	)
	{
		Spec = spec;
		Start = start;
		Goal = goal;
		Guarantee = guarantee;
		Label = $"{label} {start} -> {goal}";
		Expected = EndpointStatus();
		Optimal = PathOracle.Unreachable;
		if (Expected != PathStatus.Found)
		{
			return;
		}

		int[] distances = shared
			? PathOracle.SharedDistances(spec, start)
			: PathOracle.Distances(spec, start);
		Optimal = distances[spec.Index(goal)];
		if (Optimal == PathOracle.Unreachable)
		{
			Expected = PathStatus.NoPath;
		}
	}

	public PathWorldSpec Spec { get; }

	public PathPoint Start { get; }

	public PathPoint Goal { get; }

	public CostGuarantee Guarantee { get; }

	public string Label { get; }

	public PathStatus Expected { get; }

	/// <summary>Cheapest possible cost, or <see cref="PathOracle.Unreachable"/> when no route exists.</summary>
	public int Optimal { get; }

	/// <summary>Found when both ends are walkable tiles of the world; the search then decides.</summary>
	private PathStatus EndpointStatus()
	{
		if (
			!Spec.Contains(Start.X, Start.Y, Start.Layer)
			|| !Spec.Contains(Goal.X, Goal.Y, Goal.Layer)
		)
		{
			return PathStatus.Invalid;
		}

		if (!Spec.IsWalkable(Start))
		{
			return PathStatus.StartBlocked;
		}

		if (!Spec.IsWalkable(Goal))
		{
			return PathStatus.GoalBlocked;
		}

		return PathStatus.Found;
	}
}
