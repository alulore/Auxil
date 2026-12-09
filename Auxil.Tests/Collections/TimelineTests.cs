using System.Text.Json;
using Auxil.Collections;
using Auxil.Utilities;

namespace Auxil.Tests.Collections;

/// <summary>Tests for the timeline: ordering, ties, cancelling, the clock rules, saving and a large random comparison.</summary>
public sealed class TimelineTests
{
	private static readonly JsonSerializerOptions Compact = new();

	[Fact]
	public void TakeDue_HandsOutDueItemsInTimeOrder()
	{
		Timeline<string> timeline = new();
		timeline.Add(5.0, "late");
		timeline.Add(1.0, "early");
		timeline.Add(3.0, "middle");

		timeline.TakeDue(4.0).ShouldBe(["early", "middle"]);
		timeline.TakeDue(10.0).ShouldBe(["late"]);
	}

	[Fact]
	public void TakeDue_ItemDueExactlyNow_IsDue()
	{
		Timeline<string> timeline = new();
		timeline.Add(2.0, "now");
		timeline.Add(2.5, "later");

		timeline.TakeDue(2.0).ShouldBe(["now"]);
		timeline.Count.ShouldBe(1);
	}

	[Fact]
	public void TakeDue_SameTime_KeepsInsertionOrder()
	{
		Timeline<string> timeline = new();
		timeline.Add(1.0, "first");
		timeline.Add(0.5, "before");
		timeline.Add(1.0, "second");
		timeline.Add(1.0, "third");

		timeline.TakeDue(1.0).ShouldBe(["before", "first", "second", "third"]);
	}

	[Fact]
	public void TakeDue_TakenItemsAreGone()
	{
		Timeline<string> timeline = new();
		timeline.Add(1.0, "a");

		timeline.TakeDue(1.0);

		timeline.TakeDue(1.0).ShouldBeEmpty();
		timeline.Count.ShouldBe(0);
	}

	[Fact]
	public void TakeDue_EarlierTimeThanBefore_FindsNothingNew()
	{
		Timeline<string> timeline = new();
		timeline.Add(1.0, "a");
		timeline.Add(9.0, "z");
		timeline.TakeDue(5.0);

		timeline.TakeDue(2.0).ShouldBeEmpty();
		timeline.TakeDue(9.0).ShouldBe(["z"]);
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
	public void Cancel_RemovesTheItem_AndSecondCancelReturnsFalse()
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
	}

	[Fact]
	public void Cancel_AnItemThatWasAlreadyTaken_ReturnsFalse()
	{
		Timeline<string> timeline = new();
		TimelineHandle handle = timeline.Add(1.0, "a");
		timeline.TakeDue(1.0);

		timeline.Cancel(handle).ShouldBeFalse();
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
	public void Cancel_ManyItems_ReleasesTheirStorage()
	{
		Timeline<int> timeline = new();
		List<TimelineHandle> handles = Enumerable
			.Range(0, 5000)
			.Select(number => timeline.Add(number, number))
			.ToList();

		handles.Skip(10).ToList().ForEach(handle => timeline.Cancel(handle));

		timeline.Count.ShouldBe(10);
		timeline.TrackedCount.ShouldBe(10);
		timeline.ToState().Entries.Length.ShouldBe(10);
		timeline.TakeDue(double.MaxValue).ShouldBe(Enumerable.Range(0, 10));
	}

	[Theory]
	[InlineData(double.NaN)]
	[InlineData(double.PositiveInfinity)]
	[InlineData(double.NegativeInfinity)]
	public void NonFiniteTimes_Throw(double time)
	{
		Timeline<string> timeline = new();

		Should.Throw<ArgumentOutOfRangeException>(() => timeline.Add(time, "a"));
		Should.Throw<ArgumentOutOfRangeException>(() => timeline.TakeDue(time));
	}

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
	public void FromState_KeepsTiesAndTheCounter_SoNewItemsGoAfterOldOnes()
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
	}

	[Fact]
	public void FromState_AfterJson_BehavesTheSame()
	{
		Timeline<string> timeline = new();
		timeline.Add(3.0, "c");
		timeline.Add(1.0, "a");
		timeline.Add(3.0, "d");
		timeline.Add(2.0, "b");
		timeline.TakeDue(1.0);

		string json = Json.Serialize(timeline.ToState(), Compact);
		TimelineState<string>? state = Json.Deserialize<TimelineState<string>>(json);

		state.ShouldNotBeNull();
		json.ShouldContain("\"NextSequence\":4");
		Timeline<string>.FromState(state).TakeDue(3.0).ShouldBe(timeline.TakeDue(3.0));
	}

	[Fact]
	public void FromState_IgnoresTheOrderOfTheEntriesGiven()
	{
		TimelineState<string> state = new(
			[new(2.0, 1, "b"), new(1.0, 2, "a"), new(1.0, 0, "z")],
			3
		);

		Timeline<string>.FromState(state).TakeDue(5.0).ShouldBe(["z", "a", "b"]);
	}

	[Fact]
	public void FromState_RepeatedSequenceNumber_Throws()
	{
		TimelineState<string> state = new([new(1.0, 0, "a"), new(2.0, 0, "b")], 1);

		Should
			.Throw<ArgumentException>(() => Timeline<string>.FromState(state))
			.Message.ShouldContain("Two entries have the number 0");
	}

	[Theory]
	[InlineData(5L)]
	[InlineData(-1L)]
	public void FromState_SequenceOutsideTheCounter_Throws(long sequence)
	{
		TimelineState<string> state = new([new(1.0, sequence, "a")], 2);

		Should.Throw<ArgumentException>(() => Timeline<string>.FromState(state));
	}

	[Fact]
	public void FromState_NonFiniteTime_Throws()
	{
		TimelineState<string> state = new([new(double.NaN, 0, "a")], 1);

		Should.Throw<ArgumentOutOfRangeException>(() => Timeline<string>.FromState(state));
	}

	[Theory]
	[InlineData(1)]
	[InlineData(2)]
	[InlineData(3)]
	public void RandomOperations_ManyTies_MatchTheOracle(int seed) =>
		TimelineScenario.Run(seed, 145_000, false, 40, 40, 15).Problem.ShouldBe(string.Empty);

	[Theory]
	[InlineData(4)]
	[InlineData(5)]
	public void RandomOperations_ManyTies_SavedAndLoadedHalfway_StillMatchTheOracle(int seed) =>
		TimelineScenario.Run(seed, 145_000, true, 40, 40, 15).Problem.ShouldBe(string.Empty);

	[Theory]
	[InlineData(6, false)]
	[InlineData(7, true)]
	public void RandomOperations_DeepHeapOfOver20000Items_MatchTheOracle(int seed, bool reload)
	{
		TimelineScenarioResult result = TimelineScenario.Run(seed, 145_000, reload, 1000, 50, 1);

		result.Problem.ShouldBe(string.Empty);
		result.PeakCount.ShouldBeGreaterThan(20_000);
	}
}
