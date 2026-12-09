using Auxil.Collections;

namespace Auxil.Tests.Collections;

/// <summary>Runs random adds, cancels and takes on a real timeline and an oracle, and reports the first difference.</summary>
internal static class TimelineScenario
{
	private const int TIME_RANGE = 40;

	/// <summary>Returns an empty text when the timeline and the oracle agreed on every step.</summary>
	public static string Run(int seed, int operations, bool reloadHalfway)
	{
		Random random = new(seed);
		Timeline<int> timeline = new();
		TimelineOracle oracle = new();
		List<TimelineHandle> handles = [];
		double now = 0.0;

		for (int step = 0; step < operations; step++)
		{
			if (reloadHalfway && step == operations / 2)
			{
				timeline = Timeline<int>.FromState(timeline.ToState());
			}

			string problem = Step(random, timeline, oracle, handles, ref now, step);

			if (problem.Length > 0)
			{
				return problem;
			}
		}

		return Compare(timeline.TakeDue(double.MaxValue), oracle.TakeDue(double.MaxValue), "final");
	}

	private static string Step(
		Random random,
		Timeline<int> timeline,
		TimelineOracle oracle,
		List<TimelineHandle> handles,
		ref double now,
		int step
	)
	{
		int roll = random.Next(100);

		if (roll < 70)
		{
			double time = random.Next(TIME_RANGE);
			handles.Add(timeline.Add(time, step));
			oracle.Add(time, step);
		}
		else if (roll < 85 && handles.Count > 0)
		{
			TimelineHandle handle = handles[random.Next(handles.Count)];

			if (timeline.Cancel(handle) != oracle.Cancel(handle.Sequence))
			{
				return $"step {step}: cancel of {handle.Sequence} disagreed";
			}
		}
		else
		{
			now = random.Next(TIME_RANGE);
			string problem = Compare(timeline.TakeDue(now), oracle.TakeDue(now), $"step {step}");

			if (problem.Length > 0)
			{
				return problem;
			}
		}

		return timeline.Count == oracle.Count && timeline.NextTime == oracle.NextTime
			? string.Empty
			: $"step {step}: count {timeline.Count} vs {oracle.Count} or next time {timeline.NextTime} vs {oracle.NextTime}";
	}

	private static string Compare(List<int> actual, List<int> expected, string where) =>
		actual.SequenceEqual(expected)
			? string.Empty
			: $"{where}: took {actual.Count} items {string.Join(",", actual.Take(8))}... but expected {expected.Count} items {string.Join(",", expected.Take(8))}...";
}
