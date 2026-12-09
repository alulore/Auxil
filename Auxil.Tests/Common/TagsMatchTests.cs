using Auxil.Common;

namespace Auxil.Tests.Common;

/// <summary>Tests for matching tags against all, any and none lists.</summary>
public sealed class TagsMatchTests
{
	private static Tags<string> Sample()
	{
		Tags<string> tags = Tags<string>.Unique();
		tags.Add("guard");
		tags.Add("armed");
		tags.Add("tired");

		return tags;
	}

	[Theory]
	[ClassData(typeof(TagMatchCases))]
	public void Matches_AppliesAllAnyAndNone(
		string[] all,
		string[] any,
		string[] none,
		bool expected
	) => Sample().Matches(all, any, none).ShouldBe(expected);

	[Fact]
	public void Matches_WithNoListsAtAll_IsTrueEvenForNoTags() =>
		Tags<string>.Unique().Matches().ShouldBeTrue();

	[Fact]
	public void Matches_NamedArguments_CheckOnlyThatList()
	{
		Tags<string> tags = Sample();

		tags.Matches(all: ["guard"]).ShouldBeTrue();
		tags.Matches(any: ["mounted"]).ShouldBeFalse();
		tags.Matches(none: ["tired"]).ShouldBeFalse();
	}

	[Fact]
	public void HasAny_EmptyList_IsNoRequirementSoTrue() =>
		Tags<string>.Unique().HasAny([]).ShouldBeTrue();

	[Fact]
	public void HasAll_EmptyList_IsTrue() => Tags<string>.Unique().HasAll([]).ShouldBeTrue();

	[Fact]
	public void HasNone_EmptyList_IsTrue() => Tags<string>.Unique().HasNone([]).ShouldBeTrue();

	[Fact]
	public void HasAllAnyNone_LookAtPresenceNotCounts()
	{
		Tags<string> tags = Tags<string>.Stackable();
		tags.Add("wounded");
		tags.Add("wounded");

		tags.HasAll(["wounded"]).ShouldBeTrue();
		tags.HasAny(["wounded", "x"]).ShouldBeTrue();
		tags.HasNone(["wounded"]).ShouldBeFalse();
	}
}
