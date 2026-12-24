using System.Text.Json;
using Auxil.Collections;
using Auxil.Utilities;

namespace Auxil.Tests.Collections;

/// <summary>Tests for the timeline: ordering, ties, cancelling, the clock rules, saving and a large random comparison.</summary>
public sealed class TimelineTests
{
	private static readonly JsonSerializerOptions Compact = new();

	[Fact]
	public void TakeDue()
	{
		Timeline<string> timeline = new();
		timeline.Add(5.0, "late");
		timeline.Add(1.0, "early");
		timeline.Add(3.0, "middle");

		timeline.TakeDue(4.0).ShouldBe(["early", "middle"]);
		timeline.TakeDue(10.0).ShouldBe(["late"]);

		Timeline<string> timeline2 = new();
		timeline2.Add(2.0, "now");
		timeline2.Add(2.5, "later");

		timeline2.TakeDue(2.0).ShouldBe(["now"]);
		timeline2.Count.ShouldBe(1);

		Timeline<string> timeline3 = new();
		timeline3.Add(1.0, "first");
		timeline3.Add(0.5, "before");
		timeline3.Add(1.0, "second");
		timeline3.Add(1.0, "third");

		timeline3.TakeDue(1.0).ShouldBe(["before", "first", "second", "third"]);
	}

	[Fact]
	public void TakeDue_TakenItemsAreGone()
	{
		Timeline<string> timeline = new();
		timeline.Add(1.0, "a");

		timeline.TakeDue(1.0);

		timeline.TakeDue(1.0).ShouldBeEmpty();
		timeline.Count.ShouldBe(0);

		Timeline<string> timeline2 = new();
		timeline2.Add(1.0, "a");
		timeline2.Add(9.0, "z");
		timeline2.TakeDue(5.0);

		timeline2.TakeDue(2.0).ShouldBeEmpty();
		timeline2.TakeDue(9.0).ShouldBe(["z"]);
	}

	[Fact]
	public void Add_TimeInThePast_IsDueAtTheNextTake()
	{
		Timeline<string> timeline = new();
		timeline.TakeDue(100.0);

		timeline.Add(3.0, "overdue");

		timeline.TakeDue(100.0).ShouldBe(["overdue"]);
	}

	[Fact]
	public void NextTime_IsNullWhenEmpty_AndFollowsTheEarliestItem()
	{
		Timeline<string> timeline = new();
		timeline.NextTime.ShouldBeNull();

		TimelineHandle early = timeline.Add(2.0, "early");
		timeline.Add(7.0, "late");
		timeline.NextTime.ShouldBe(2.0);

		timeline.Cancel(early);
		timeline.NextTime.ShouldBe(7.0);

		timeline.TakeDue(7.0);
		timeline.NextTime.ShouldBeNull();
	}

	[Fact]
	public void Cancel()
	{
		Timeline<string> timeline = new();
		timeline.Add(1.0, "keep");
		TimelineHandle handle = timeline.Add(1.0, "drop");
		timeline.Add(1.0, "keep too");

		timeline.Cancel(handle).ShouldBeTrue();
		timeline.Cancel(handle).ShouldBeFalse();
		timeline.Contains(handle).ShouldBeFalse();

		timeline.Count.ShouldBe(2);
		timeline.TakeDue(1.0).ShouldBe(["keep", "keep too"]);

		Timeline<string> timeline2 = new();
		TimelineHandle handle2 = timeline2.Add(1.0, "a");
		timeline2.TakeDue(1.0);

		timeline2.Cancel(handle2).ShouldBeFalse();

		Timeline<int> timeline3 = new();
		List<TimelineHandle> handles = Enumerable
			.Range(0, 5000)
			.Select(number => timeline3.Add(number, number))
			.ToList();

		handles.Skip(10).ToList().ForEach(handle3 => timeline3.Cancel(handle3));

		timeline3.Count.ShouldBe(10);
		timeline3.TrackedCount.ShouldBe(10);
		timeline3.ToState().Entries.Length.ShouldBe(10);
		timeline3.TakeDue(double.MaxValue).ShouldBe(Enumerable.Range(0, 10));
	}

	[Fact]
	public void Clear_RemovesEverything_AndOldHandlesCannotCancelNewItems()
	{
		Timeline<string> timeline = new();
		TimelineHandle old = timeline.Add(1.0, "old");

		timeline.Clear();
		TimelineHandle fresh = timeline.Add(1.0, "new");

		timeline.Cancel(old).ShouldBeFalse();
		timeline.Contains(fresh).ShouldBeTrue();
		fresh.Sequence.ShouldBe(1L);
		timeline.TakeDue(1.0).ShouldBe(["new"]);
	}

	[Fact]
	public void NonFiniteTimes_Throw() =>
		Cases.Each(
			(double time) =>
			{
				Timeline<string> timeline = new();

				Should.Throw<ArgumentOutOfRangeException>(() => timeline.Add(time, "a"));
				Should.Throw<ArgumentOutOfRangeException>(() => timeline.TakeDue(time));
			},
			[double.NaN, double.PositiveInfinity, double.NegativeInfinity]
		);

	[Fact]
	public void ToState_ListsItemsInTheOrderTheyComeOut()
	{
		Timeline<string> timeline = new();
		timeline.Add(2.0, "b");
		timeline.Add(1.0, "a");
		timeline.Add(2.0, "c");

		TimelineState<string> state = timeline.ToState();

		state.Entries.Select(entry => entry.Item).ShouldBe(["a", "b", "c"]);
		state.NextSequence.ShouldBe(3L);
	}

	[Fact]
	public void FromState()
	{
		Timeline<string> timeline = new();
		timeline.Add(1.0, "first");
		TimelineHandle second = timeline.Add(1.0, "second");
		timeline.Add(1.0, "third");
		timeline.TakeDue(0.0);

		Timeline<string> loaded = Timeline<string>.FromState(timeline.ToState());
		TimelineHandle added = loaded.Add(1.0, "fourth");

		added.Sequence.ShouldBe(3L);
		loaded.Cancel(second).ShouldBeTrue();
		loaded.TakeDue(1.0).ShouldBe(["first", "third", "fourth"]);

		Timeline<string> timeline2 = new();
		timeline2.Add(3.0, "c");
		timeline2.Add(1.0, "a");
		timeline2.Add(3.0, "d");
		timeline2.Add(2.0, "b");
		timeline2.TakeDue(1.0);

		string json = Json.Serialize(timeline2.ToState(), Compact);
		TimelineState<string>? state = Json.Deserialize<TimelineState<string>>(json);

		state.ShouldNotBeNull();
		json.ShouldContain("\"NextSequence\":4");
		Timeline<string>.FromState(state).TakeDue(3.0).ShouldBe(timeline2.TakeDue(3.0));

		TimelineState<string> state2 = new(
			[new(2.0, 1, "b"), new(1.0, 2, "a"), new(1.0, 0, "z")],
			3
		);

		Timeline<string>.FromState(state2).TakeDue(5.0).ShouldBe(["z", "a", "b"]);

		TimelineState<string> state3 = new([new(1.0, 0, "a"), new(2.0, 0, "b")], 1);

		Should
			.Throw<ArgumentException>(() => Timeline<string>.FromState(state3))
			.Message.ShouldContain("Two entries have the number 0");

		Cases.Each(
			(long sequence) =>
			{
				TimelineState<string> state4 = new([new(1.0, sequence, "a")], 2);

				Should.Throw<ArgumentException>(() => Timeline<string>.FromState(state4));
			},
			[5L, -1L]
		);
	}

	[Fact]
	public void FromState_NonFiniteTime_Throws()
	{
		TimelineState<string> state = new([new(double.NaN, 0, "a")], 1);

		Should.Throw<ArgumentOutOfRangeException>(() => Timeline<string>.FromState(state));
	}

	[Fact]
	public void RandomOperations()
	{
		Cases.Each(
			(int seed) =>
				TimelineScenario.Run(seed, 5_000, false, 40, 40, 15).Problem.ShouldBe(string.Empty),
			[1, 2, 3]
		);

		Cases.Each(
			(int seed) =>
				TimelineScenario.Run(seed, 5_000, true, 40, 40, 15).Problem.ShouldBe(string.Empty),
			[4, 5]
		);

		Cases.Each(
			(int seed, bool reload) =>
			{
				TimelineScenarioResult result = TimelineScenario.Run(
					seed,
					5_000,
					reload,
					1000,
					50,
					1
				);

				result.Problem.ShouldBe(string.Empty);
				result.PeakCount.ShouldBeGreaterThan(2_000);
			},
			[(6, false), (7, true)]
		);
	}
}
