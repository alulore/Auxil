using System.Text.Json;
using Auxil.Common;
using Auxil.Utilities;

namespace Auxil.Tests.Common;

/// <summary>Tests for the audit fixes and additions of tags: overflow, order, return values, comparer and saving.</summary>
public sealed class TagsStateTests
{
	private static readonly JsonSerializerOptions Compact = new();

	private static Tags<string> Stacked(string tag, int count) =>
		Tags<string>.FromState(new TagsState<string>(true, [new TagCount<string>(tag, count)]));

	[Fact]
	public void Add_AtTheLargestCount_StopsInsteadOfWrappingToNegative()
	{
		Tags<string> tags = Stacked("wounded", int.MaxValue);

		tags.Add("wounded").ShouldBeFalse();

		tags.Count("wounded").ShouldBe(int.MaxValue);
		tags.Has("wounded").ShouldBeTrue();
	}

	[Fact]
	public void Consume_FromTheLargestCount_CountsDownAndAddWorksAgain()
	{
		Tags<string> tags = Stacked("wounded", int.MaxValue);

		tags.Consume("wounded").ShouldBeTrue();
		tags.Add("wounded").ShouldBeTrue();

		tags.Count("wounded").ShouldBe(int.MaxValue);
	}

	[Fact]
	public void Remove_And_Consume_SayWhetherTheTagWasThere()
	{
		Tags<string> tags = Tags<string>.Stackable();
		tags.Add("a");
		tags.Add("a");
		tags.Add("b");

		tags.Consume("a").ShouldBeTrue();
		tags.Remove("a").ShouldBeTrue();
		tags.Remove("a").ShouldBeFalse();
		tags.Consume("a").ShouldBeFalse();
		tags.Consume("b").ShouldBeTrue();
		tags.Consume("b").ShouldBeFalse();
	}

	[Fact]
	public void ToArray_IsInFirstAddedOrder_EvenAfterRemovalsAndReAdds()
	{
		Tags<string> tags = Tags<string>.Unique();
		string[] names = ["c", "a", "d", "b", "e"];
		names.ToList().ForEach(name => tags.Add(name));

		tags.Remove("a");
		tags.Remove("d");
		tags.Add("d");
		tags.Add("f");
		tags.Add("a");

		tags.ToArray().ShouldBe(["c", "b", "e", "d", "f", "a"]);
		tags.DistinctCount.ShouldBe(6);
	}

	[Fact]
	public void ToArray_AfterManyChanges_StillFollowsInsertionOrder()
	{
		Tags<int> tags = Tags<int>.Unique();
		Enumerable.Range(0, 200).ToList().ForEach(number => tags.Add(number));
		Enumerable
			.Range(0, 200)
			.Where(number => number % 3 == 0)
			.ToList()
			.ForEach(number => tags.Remove(number));
		Enumerable
			.Range(0, 200)
			.Where(number => number % 6 == 0)
			.ToList()
			.ForEach(number => tags.Add(number));

		int[] expected =
		[
			.. Enumerable.Range(0, 200).Where(number => number % 3 != 0),
			.. Enumerable.Range(0, 200).Where(number => number % 6 == 0),
		];

		tags.ToArray().ShouldBe(expected);
	}

	[Fact]
	public void Comparer_DecidesWhenTagsAreTheSame()
	{
		Tags<string> tags = Tags<string>.Stackable(StringComparer.OrdinalIgnoreCase);

		tags.Add("Guard");
		tags.Add("GUARD");

		tags.Count("guard").ShouldBe(2);
		tags.DistinctCount.ShouldBe(1);
		tags.Remove("gUARD").ShouldBeTrue();
	}

	[Fact]
	public void ToState_RoundTrips_WithCountsOrderAndStackability()
	{
		Tags<string> tags = Tags<string>.Stackable();
		tags.Add("b");
		tags.Add("a");
		tags.Add("b");

		Tags<string> loaded = Tags<string>.FromState(tags.ToState());
		loaded.Add("c");

		loaded.IsStackable.ShouldBeTrue();
		loaded.Count("b").ShouldBe(2);
		loaded.ToArray().ShouldBe(["b", "a", "c"]);
	}

	[Fact]
	public void ToState_AfterJson_IsTheSame()
	{
		Tags<string> tags = Tags<string>.Stackable();
		tags.Add("x");
		tags.Add("y");
		tags.Add("x");

		string json = Json.Serialize(tags.ToState(), Compact);
		TagsState<string>? state = Json.Deserialize<TagsState<string>>(json);

		state.ShouldNotBeNull();
		json.ShouldBe(
			"{\"IsStackable\":true,\"Entries\":[{\"Tag\":\"x\",\"Count\":2},{\"Tag\":\"y\",\"Count\":1}]}"
		);
		Tags<string>.FromState(state).ToState().ShouldBe(tags.ToState(), new TagsStateComparer());
	}

	[Fact]
	public void FromState_UniqueWithACountAboveOne_Throws()
	{
		TagsState<string> state = new(false, [new TagCount<string>("a", 2)]);

		Should
			.Throw<ArgumentException>(() => Tags<string>.FromState(state))
			.Message.ShouldContain("exactly 1");
	}

	[Fact]
	public void FromState_ZeroCount_Throws()
	{
		TagsState<string> state = new(true, [new TagCount<string>("a", 0)]);

		Should
			.Throw<ArgumentException>(() => Tags<string>.FromState(state))
			.Message.ShouldContain("at least 1");
	}

	[Fact]
	public void FromState_TagListedTwice_Throws()
	{
		TagsState<string> state = new(
			true,
			[new TagCount<string>("a", 1), new TagCount<string>("a", 1)]
		);

		Should
			.Throw<ArgumentException>(() => Tags<string>.FromState(state))
			.Message.ShouldContain("listed twice");
	}
}
