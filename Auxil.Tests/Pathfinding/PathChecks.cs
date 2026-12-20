using Auxil.Pathfinding;
using Auxil.Randomness;

namespace Auxil.Tests.Pathfinding;

/// <summary>Assertions that compare the library with the reference search over random worlds.</summary>
public static class PathChecks
{
	/// <summary>
	/// Builds <paramref name="worlds"/> random worlds and runs random queries on each with the given
	/// algorithm, with and without smoothing, checking status, cost, validity and determinism.
	/// </summary>
	public static void MatchesOracle(
		PathfinderAlgorithm algorithm,
		CostGuarantee guarantee,
		WorldKind kind,
		int worlds
	)
	{
		for (int world = 0; world < OracleScale.Worlds(worlds); world++)
		{
			ulong seed = (ulong)(world * 7919 + (int)kind * 31);
			PathWorldSpec spec = PathWorldGenerator.Shared(seed, kind);
			string label = $"{algorithm} {kind} seed={seed}";
			using Pathfinder finder = spec.BuildFinder(algorithm);
			using Pathfinder twin = spec.BuildFinder(algorithm);
			Dice dice = new Seed(seed).At("queries").Dice();
			for (int query = 0; query < 8; query++)
			{
				QueryCase queryCase = new(
					spec,
					PathWorldGenerator.RandomPoint(spec, dice),
					PathWorldGenerator.RandomPoint(spec, dice),
					guarantee,
					label,
					shared: true
				);
				RunQuery(queryCase, finder, twin);
			}

			if (guarantee == CostGuarantee.Optimal)
			{
				PathProperties.Hold(spec, algorithm, finder, seed, label);
			}
		}
	}

	/// <summary>Runs one check and names the query when the library throws instead of answering.</summary>
	private static void RunQuery(QueryCase query, Pathfinder finder, Pathfinder twin)
	{
		try
		{
			CheckQuery(query, finder, twin);
		}
		catch (Exception exception) when (exception is not ShouldAssertException)
		{
			throw new InvalidOperationException(query.Label, exception);
		}
	}

	private static void CheckQuery(QueryCase query, Pathfinder finder, Pathfinder twin)
	{
		finder.Options.Smooth = false;
		twin.Options.Smooth = false;
		PathResult raw = finder.FindPath(query.Start, query.Goal);
		raw.Status.ShouldBe(query.Expected, query.Label);
		if (!raw.Found)
		{
			return;
		}

		CheckRoute(query, raw);
		CheckSameRoute(raw, twin.FindPath(query.Start, query.Goal), query.Label);
		CheckSameRoute(raw, finder.FindPath(query.Start, query.Goal), query.Label + " (repeat)");
		finder.Options.Smooth = true;
		CheckSmoothed(query, finder.FindPath(query.Start, query.Goal), raw);
	}

	private static void CheckRoute(QueryCase query, PathResult result)
	{
		result.Points[0].ShouldBe(query.Start, query.Label);
		result.Points[^1].ShouldBe(query.Goal, query.Label);
		int walked = PathOracle.WalkCost(query.Spec, result.Points);
		walked.ShouldNotBe(-1, query.Label + " has an illegal step");
		result.Cost.ShouldBe(walked, query.Label + " reported cost differs from the walked cost");
		if (query.Guarantee == CostGuarantee.Optimal)
		{
			result.Cost.ShouldBe(query.Optimal, query.Label);
		}
		else
		{
			result.Cost.ShouldBeGreaterThanOrEqualTo(query.Optimal, query.Label);
		}
	}

	private static void CheckSameRoute(PathResult first, PathResult second, string label)
	{
		second.Status.ShouldBe(first.Status, label);
		second.Cost.ShouldBe(first.Cost, label);
		second.Points.ShouldBe(first.Points, label + " route differs between runs");
	}

	/// <summary>
	/// Smoothing keeps the cost and the end points, and each leg between waypoints is a straight
	/// run that costs exactly the octile distance (so every tile on it is walkable plain ground).
	/// </summary>
	private static void CheckSmoothed(QueryCase query, PathResult smoothed, PathResult raw)
	{
		smoothed.Found.ShouldBeTrue(query.Label);
		smoothed.Cost.ShouldBe(raw.Cost, query.Label + " smoothing changed the cost");
		smoothed.Points[0].ShouldBe(query.Start, query.Label);
		smoothed.Points[^1].ShouldBe(query.Goal, query.Label);
		smoothed.Points.Count.ShouldBeLessThanOrEqualTo(raw.Points.Count, query.Label);
		int total = 0;
		for (int i = 1; i < smoothed.Points.Count; i++)
		{
			total += LegCost(query, smoothed.Points[i - 1], smoothed.Points[i]);
		}

		if (query.Guarantee == CostGuarantee.Optimal)
		{
			total.ShouldBe(smoothed.Cost, query.Label + " smoothed legs do not add up to the cost");
		}
		else
		{
			total.ShouldBeLessThanOrEqualTo(smoothed.Cost, query.Label);
		}
	}

	/// <summary>A neighbouring leg is one legal step; a longer leg is a straight run costing exactly the octile distance.</summary>
	private static int LegCost(QueryCase query, PathPoint from, PathPoint to)
	{
		bool adjacent =
			Math.Abs(to.X - from.X) <= 1 && Math.Abs(to.Y - from.Y) <= 1 && from.Layer == to.Layer
			|| from.X == to.X && from.Y == to.Y;
		if (adjacent)
		{
			query.Spec.IsLegalStep(from, to).ShouldBeTrue(query.Label + $" step {from} -> {to}");
			return query.Spec.StepCost(from, to);
		}

		PathOracle
			.StraightRunCost(query.Spec, from, to)
			.ShouldBe(Octile(from, to), query.Label + $" leg {from} -> {to} is not a straight run");
		return Octile(from, to);
	}

	private static int Octile(PathPoint from, PathPoint to)
	{
		int dx = Math.Abs(to.X - from.X);
		int dy = Math.Abs(to.Y - from.Y);
		return from.Layer != to.Layer ? 10 : 10 * Math.Max(dx, dy) + 4 * Math.Min(dx, dy);
	}
}
