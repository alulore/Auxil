using Auxil.Collections;

namespace Auxil.Tests.Collections;

/// <summary>Runs random adds, cancels and takes on a real timeline and an oracle, and reports the first difference.</summary>
internal static class TimelineScenario
{
	private const int CANCEL_PERCENT = 15;

	/// <summary>Adds items at times below <paramref name="timeRange" />, takes at times below <paramref name="takeLimit" />, and takes <paramref name="takePercent" /> percent of the steps.</summary>
	public static TimelineScenarioResult Run(
		int seed,
		int operations,
		bool reloadHalfway,
		int timeRange,
		int takeLimit,
		int takePercent
	)
	{
		Random random = new(seed);
		Timeline<int> timeline = new();
		TimelineOracle oracle = new();
		List<TimelineHandle> handles = [];
		int peak = 0;

		for (int step = 0; step < operations; step++)
		{
			if (reloadHalfway && step == operations / 2)
			{
				timeline = Timeline<int>.FromState(timeline.ToState());
			}

			int roll = random.Next(100);
			string problem = roll switch
			{
				_ when roll < CANCEL_PERCENT => Cancel(random, timeline, oracle, handles, step),
				_ when roll < CANCEL_PERCENT + takePercent => Take(
					random.Next(takeLimit),
					timeline,
					oracle,
					step
				),
				_ => Add(random.Next(timeRange), timeline, oracle, handles, step),
			};

			peak = Math.Max(peak, timeline.Count);

			if (problem.Length > 0)
			{
				return new TimelineScenarioResult(problem, peak);
			}
		}

		string last = Compare(
			timeline.TakeDue(double.MaxValue),
			oracle.TakeDue(double.MaxValue),
			"final"
		);

		return new TimelineScenarioResult(last, peak);
	}

	private static string Add(
		double time,
		Timeline<int> timeline,
		TimelineOracle oracle,
		List<TimelineHandle> handles,
		int step
	)
	{
		handles.Add(timeline.Add(time, step));
		oracle.Add(time, step);

		return Agree(timeline, oracle, step);
	}

	private static string Cancel(
		Random random,
		Timeline<int> timeline,
		TimelineOracle oracle,
		List<TimelineHandle> handles,
		int step
	)
	{
		if (handles.Count == 0)
		{
			return string.Empty;
		}

		TimelineHandle handle = handles[random.Next(handles.Count)];

		return timeline.Cancel(handle) == oracle.Cancel(handle.Sequence)
			? Agree(timeline, oracle, step)
			: $"step {step}: cancel of {handle.Sequence} disagreed";
	}

	private static string Take(double now, Timeline<int> timeline, TimelineOracle oracle, int step)
	{
		string problem = Compare(timeline.TakeDue(now), oracle.TakeDue(now), $"step {step}");

		return problem.Length > 0 ? problem : Agree(timeline, oracle, step);
	}

	private static string Agree(Timeline<int> timeline, TimelineOracle oracle, int step) =>
		timeline.Count == oracle.Count && timeline.NextTime == oracle.NextTime
			? string.Empty
			: $"step {step}: count {timeline.Count} vs {oracle.Count} or next time {timeline.NextTime} vs {oracle.NextTime}";

	private static string Compare(List<int> actual, List<int> expected, string where) =>
		actual.SequenceEqual(expected)
			? string.Empty
			: $"{where}: took {actual.Count} items {string.Join(",", actual.Take(8))}... but expected {expected.Count} items {string.Join(",", expected.Take(8))}...";
}
