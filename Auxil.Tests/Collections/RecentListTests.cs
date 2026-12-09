using System.Text.Json;
using Auxil.Collections;

namespace Auxil.Tests.Collections;

/// <summary>Tests for the recent list: order, moving repeats, forgetting, freshness and saving.</summary>
public sealed class RecentListTests
{
	[Fact]
	public void Enumerate_GoesNewestToOldest()
	{
		RecentList<string> list = Filled(5, "a", "b", "c");

		list.ShouldBe(["c", "b", "a"]);
		list.Newest.ShouldBe("c");
		list.Count.ShouldBe(3);
	}

	[Fact]
	public void Add_WhenFull_ForgetsTheOldest()
	{
		RecentList<int> list = Filled(3, 1, 2, 3, 4, 5);

		list.ShouldBe([5, 4, 3]);
		list.Count.ShouldBe(3);
		list.Contains(2).ShouldBeFalse();
	}

	[Fact]
	public void Add_AnItemAlreadyThere_MovesItToNewest()
	{
		RecentList<string> list = Filled(4, "a", "b", "c", "d");

		list.Add("b");

		list.ShouldBe(["b", "d", "c", "a"]);
		list.Count.ShouldBe(4);
	}

	[Fact]
	public void Add_TheNewestAgain_ChangesNothing()
	{
		RecentList<string> list = Filled(3, "a", "b");

		list.Add("b");

		list.ShouldBe(["b", "a"]);
	}

	[Fact]
	public void Add_AMovedItemOnAFullList_DoesNotForgetAnythingElse()
	{
		RecentList<int> list = Filled(3, 1, 2, 3);

		list.Add(1);

		list.ShouldBe([1, 3, 2]);
	}

	[Fact]
	public void AgeOf_IsZeroForNewestAndMinusOneWhenAbsent()
	{
		RecentList<string> list = Filled(5, "a", "b", "c");

		list.AgeOf("c").ShouldBe(0);
		list.AgeOf("a").ShouldBe(2);
		list.AgeOf("zzz").ShouldBe(-1);
	}

	[Fact]
	public void Freshness_FallsLinearlyFromOneAndIsZeroWhenAbsent()
	{
		RecentList<string> list = Filled(4, "a", "b", "c", "d");

		list.Freshness("d").ShouldBe(1.0);
		list.Freshness("c").ShouldBe(0.75);
		list.Freshness("b").ShouldBe(0.5);
		list.Freshness("a").ShouldBe(0.25);
		list.Freshness("x").ShouldBe(0.0);
	}

	[Fact]
	public void Remove_ForgetsAnItemAndKeepsTheOrderOfTheRest()
	{
		RecentList<int> list = Filled(5, 1, 2, 3, 4);

		list.Remove(3).ShouldBeTrue();
		list.Remove(9).ShouldBeFalse();

		list.ShouldBe([4, 2, 1]);
		list.Freshness(2).ShouldBe(0.8);
	}

	[Fact]
	public void Remove_TheNewest_MakesThePreviousOneNewest()
	{
		RecentList<int> list = Filled(3, 1, 2, 3);

		list.Remove(3);
		list.Add(4);

		list.Newest.ShouldBe(4);
		list.ShouldBe([4, 2, 1]);
	}

	[Fact]
	public void Clear_ForgetsEverything()
	{
		RecentList<int> list = Filled(3, 1, 2, 3, 4);

		list.Clear();
		list.Add(9);

		list.ShouldBe([9]);
		list.Count.ShouldBe(1);
	}

	[Fact]
	public void Newest_WhenEmpty_Throws() =>
		Should.Throw<InvalidOperationException>(() => new RecentList<int>(2).Newest);

	[Fact]
	public void Constructor_WithNoCapacity_Throws() =>
		Should.Throw<ArgumentOutOfRangeException>(() => new RecentList<int>(0));

	[Fact]
	public void Comparer_DecidesWhenItemsAreTheSame()
	{
		RecentList<string> list = FilledWith(StringComparer.OrdinalIgnoreCase, 3, "Hello", "bye");

		list.Add("HELLO");

		list.ShouldBe(["HELLO", "bye"]);
		list.Contains("BYE").ShouldBeTrue();
	}

	[Fact]
	public void ManyAdds_StayConsistentWithASimpleModel()
	{
		int[] items = [.. Enumerable.Range(0, 300).Select(i => (i * 7) % 11)];
		RecentList<int> list = Filled(4, items);
		List<int> expected = Model(4, items);

		list.ShouldBe(expected);
	}

	[Fact]
	public void ToState_ListsOldestFirstWithTheCapacity()
	{
		RecentList<string> list = Filled(5, "a", "b", "c");

		RecentListState<string> state = list.ToState();

		state.Items.ShouldBe(["a", "b", "c"]);
		state.Capacity.ShouldBe(5);
	}

	[Fact]
	public void FromState_RestoresOrderAndContinuesIdentically()
	{
		RecentList<int> list = Filled(4, 1, 2, 3, 4, 5, 3);

		RecentList<int> restored = RecentList<int>.FromState(list.ToState());
		list.Add(8);
		restored.Add(8);

		restored.ShouldBe(list);
		restored.Capacity.ShouldBe(4);
	}

	[Fact]
	public void State_SurvivesAJsonRoundTrip()
	{
		RecentList<string> list = Filled(3, "a", "b", "c", "d");

		string json = JsonSerializer.Serialize(list.ToState());
		RecentListState<string>? state = JsonSerializer.Deserialize<RecentListState<string>>(json);

		json.ShouldBe("{\"Items\":[\"b\",\"c\",\"d\"],\"Capacity\":3}");
		RecentList<string>.FromState(state.ShouldNotBeNull()).ShouldBe(["d", "c", "b"]);
	}

	[Fact]
	public void FromState_WithTooManyItemsOrARepeat_Throws()
	{
		Should.Throw<ArgumentException>(() =>
			RecentList<int>.FromState(new RecentListState<int>([1, 2, 3], 2))
		);
		Should.Throw<ArgumentException>(() =>
			RecentList<int>.FromState(new RecentListState<int>([1, 1], 3))
		);
	}

	private static RecentList<T> Filled<T>(int capacity, params T[] items) =>
		FilledWith(EqualityComparer<T>.Default, capacity, items);

	private static RecentList<T> FilledWith<T>(
		IEqualityComparer<T> comparer,
		int capacity,
		params T[] items
	)
	{
		RecentList<T> list = new(capacity, comparer);

		foreach (T item in items)
		{
			list.Add(item);
		}

		return list;
	}

	private static List<int> Model(int capacity, int[] items)
	{
		List<int> newestFirst = [];

		foreach (int item in items)
		{
			newestFirst.Remove(item);
			newestFirst.Insert(0, item);

			if (newestFirst.Count > capacity)
			{
				newestFirst.RemoveAt(capacity);
			}
		}

		return newestFirst;
	}
}
