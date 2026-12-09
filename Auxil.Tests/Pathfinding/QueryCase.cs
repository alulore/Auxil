using Auxil.Pathfinding;

namespace Auxil.Tests.Pathfinding;

/// <summary>One start/goal question on a world, with the reference answer worked out up front.</summary>
public sealed class QueryCase
{
	public QueryCase(
		PathWorldSpec spec,
		PathPoint start,
		PathPoint goal,
		CostGuarantee guarantee,
		string label
	)
	{
		Spec = spec;
		Start = start;
		Goal = goal;
		Guarantee = guarantee;
		Label = $"{label} {start} -> {goal}";
		Expected = ExpectedStatus();
		Optimal =
			Expected == PathStatus.Found
				? PathOracle.Distance(spec, start, goal)
				: PathOracle.Unreachable;
	}

	public PathWorldSpec Spec { get; }

	public PathPoint Start { get; }

	public PathPoint Goal { get; }

	public CostGuarantee Guarantee { get; }

	public string Label { get; }

	public PathStatus Expected { get; }

	/// <summary>Cheapest possible cost, or <see cref="PathOracle.Unreachable"/> when no route exists.</summary>
	public int Optimal { get; }

	private PathStatus ExpectedStatus()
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

		return PathOracle.Distance(Spec, Start, Goal) == PathOracle.Unreachable
			? PathStatus.NoPath
			: PathStatus.Found;
	}
}
